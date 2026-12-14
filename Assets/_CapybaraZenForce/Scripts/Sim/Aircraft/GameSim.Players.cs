using System;
using System.Collections.Generic;

namespace CapybaraZenForce.Sim
{
    public sealed partial class GameSim
    {
        public const float PlayerMargin = 0.4f;

        private Player CreatePlayer(int index, PlayerSetup setup)
        {
            setup = setup ?? new PlayerSetup();
            Player p = new Player();
            p.Index = index;
            p.Setup = setup;
            p.Rules = Rules;
            p.Aircraft = Content.Aircraft(setup.AircraftId) ?? Content.Aircrafts[0];
            p.Pilot = Content.Pilot(setup.PilotId) ?? Content.Pilots[0];
            p.UpgradeStacks = new int[Content.Upgrades.Count];
            p.X = p.PrevX = Players != null && Config.Players.Length > 1 ? (index == 0 ? -1.6f : 1.6f) : 0f;
            p.Y = p.PrevY = -Field.HalfH + 2.6f;
            p.Cores = new CoreEffects();

            string primaryId = setup.PrimaryWeaponId ?? p.Aircraft.PrimaryWeaponId;
            p.Primary = WeaponFactory.CreatePrimary(primaryId) ?? WeaponFactory.CreatePrimary("orange_vulcan");
            p.Elements = p.Primary.Def.Elements | Element.Zen;

            p.MaxHp = 0; p.MaxShields = 0;
            p.RecomputeStats(Diff);
            p.Hp = p.MaxHp;
            p.Shields = p.MaxShields;
            p.ShieldRegenTimer = p.ShieldRegenTime;
            p.XpToNext = UpgradeSystem.XpForLevel(1);
            p.SpecialCooldown = p.SpecialCooldownMax * 0.5f;
            p.SpecialCharges = 0;

            string[] secs = setup.SecondaryIds ?? Array.Empty<string>();
            if (secs.Length == 0 && p.Aircraft.DefaultSecondaryId != null) secs = new[] { p.Aircraft.DefaultSecondaryId };
            for (int i = 0; i < secs.Length && i < 2; i++)
            {
                WeaponDef wd = Content.Weapon(secs[i]);
                if (wd == null || wd.Slot != WeaponSlot.Secondary) continue;
                UpgradeSystem.GrantSecondary(this, p, wd);
            }
            p.RecomputeStats(Diff);
            p.Shields = p.MaxShields;
            return p;
        }

        // =========================================================================================
        //  Movement
        // =========================================================================================

        private void StepPlayerMovement(Player p, InputFrame input, float dt)
        {
            p.PrevX = p.X; p.PrevY = p.Y;
            if (p.Invuln > 0f) p.Invuln -= dt;
            if (p.HitFlash > 0f) p.HitFlash -= dt;
            if (p.GrazeFlash > 0f) p.GrazeFlash -= dt;
            if (p.SlipperyTime > 0f) p.SlipperyTime -= dt;
            if (p.SpeedBoostTime > 0f) p.SpeedBoostTime -= dt;
            if (p.WeaponsJammedTime > 0f) p.WeaponsJammedTime -= dt;
            if (p.ChilledTime > 0f) p.ChilledTime -= dt;

            if (p.Down)
            {
                // A downed aircraft drifts gently; in co-op the partner can revive it (see StepCoop).
                p.Vx = 0f; p.Vy = 0f;
                p.Y = MathX.Approach(p.Y, -Field.HalfH + 1.6f, 1.2f * dt);
                p.PushX = p.PushY = 0f;
                return;
            }

            p.Focus = input.focus;
            float speed = p.MoveSpeed * (input.focus ? 0.45f : 1f) * (p.SpeedBoostTime > 0f ? 1.35f : 1f);
            if (p.Mods.Has(Stat.SurvivalOverdrive)) speed *= 1.1f;
            if (p.ChilledTime > 0f) speed *= 0.62f;
            float wantVx, wantVy;
            if (input.dragging)
            {
                // Relative touch drag: follow the finger delta 1:1 up to a generous speed cap (keeps Mobility meaningful).
                float sens = MathX.Clamp(p.Setup.TouchSensitivity, 0.4f, 2.5f);
                float dx = input.dragX * sens, dy = input.dragY * sens;
                float max = speed * 2.4f * dt;
                float len = MathF.Sqrt(dx * dx + dy * dy);
                if (len > max && len > 1e-6f) { dx *= max / len; dy *= max / len; }
                wantVx = dx / dt; wantVy = dy / dt;
            }
            else
            {
                float mx = MathX.Clamp(input.moveX, -1f, 1f), my = MathX.Clamp(input.moveY, -1f, 1f);
                float len = MathF.Sqrt(mx * mx + my * my);
                if (len > 1f) { mx /= len; my /= len; }
                wantVx = mx * speed; wantVy = my * speed;
            }

            if (p.SlipperyTime > 0f)
            {
                // Slippery ice: velocity eases towards the request instead of snapping.
                float k = 1f - MathF.Exp(-2.2f * dt);
                p.Vx += (wantVx - p.Vx) * k; p.Vy += (wantVy - p.Vy) * k;
            }
            else { p.Vx = wantVx; p.Vy = wantVy; }

            p.X += (p.Vx + p.PushX) * dt;
            p.Y += (p.Vy + p.PushY) * dt;
            p.PushX = p.PushY = 0f;

            float limX = Field.HalfW - PlayerMargin, limYTop = Field.HalfH - 1.2f, limYBottom = -Field.HalfH + 0.7f;
            if (p.X < -limX) { p.X = -limX; if (p.Vx < 0f) p.Vx = 0f; }
            if (p.X > limX) { p.X = limX; if (p.Vx > 0f) p.Vx = 0f; }
            if (p.Y < limYBottom) { p.Y = limYBottom; if (p.Vy < 0f) p.Vy = 0f; }
            if (p.Y > limYTop) { p.Y = limYTop; if (p.Vy > 0f) p.Vy = 0f; }

            float bankTarget = MathX.Clamp((p.X - p.PrevX) / dt / MathX.Max(1f, p.MoveSpeed), -1f, 1f);
            p.Bank = MathX.Approach(p.Bank, bankTarget, 6f * dt);
        }

        // =========================================================================================
        //  Combat (weapons, special, Zen, regeneration)
        // =========================================================================================

        private void StepPlayerCombat(Player p, InputFrame input, float dt)
        {
            if (p.Down) { p.Firing = false; return; }
            p.NoHitTime += dt;

            // Shield regeneration.
            if (p.Shields < p.MaxShields)
            {
                p.ShieldRegenTimer -= dt;
                if (p.ShieldRegenTimer <= 0f) RestoreShield(p, 1);
            }
            else p.ShieldRegenTimer = p.ShieldRegenTime;

            // Calm is rewarded: staying unhurt slowly fills the Zen meter (lets young players charge it without grazing).
            if (p.NoHitTime > 4f && !p.ZenActive) AddZenRaw(p, 0.55f * dt * p.ZenGainMul);

            bool jammed = p.WeaponsJammedTime > 0f;
            bool firing = !jammed && (p.Setup.AutoFire || input.fire);
            p.Firing = firing;
            p.FireHeldTime = firing ? p.FireHeldTime + dt : 0f;

            p.Primary.Step(this, p, dt, firing);
            for (int i = 0; i < p.Secondaries.Count; i++) p.Secondaries[i].Step(this, p, dt, !jammed);
            p.Cores.Step(this, p, dt);

            SpecialAbilities.Step(this, p, dt, !jammed && (input.special || (p.Setup.AutoSpecial && SpecialAbilities.AutoWants(this, p))));
            ZenSystem.Step(this, p, dt, input.zen);
        }

        // =========================================================================================
        //  Collisions against the player
        // =========================================================================================

        private void CollidePlayers(float dt)
        {
            EnemyBullet[] bullets = Bullets.Items;
            for (int k = 0; k < Players.Length; k++)
            {
                Player p = Players[k];
                if (p.Down) continue;
                ushort bit = (ushort)(1 << k);
                float grazeR = p.GrazeRadius;
                bool vulnerable = p.IsVulnerable;

                for (int i = Bullets.Count - 1; i >= 0; i--)
                {
                    ref EnemyBullet b = ref bullets[i];
                    float dx = b.x - p.X, dy = b.y - p.Y;
                    float d2 = dx * dx + dy * dy;
                    float gr = grazeR + b.radius;
                    if (d2 > gr * gr) continue;
                    float hr = p.HitboxRadius + b.radius * 0.72f;    // hostile shots look bigger than they hit
                    if (d2 <= hr * hr)
                    {
                        if (b.delay > 0f && b.age < 0.25f) continue;  // never punish a bullet that spawned on top of the player
                        if (p.ZenActive)
                        {
                            PurifyBullet(p, i);
                            continue;
                        }
                        if (vulnerable)
                        {
                            if ((b.flags & BulletFlags.Chill) != 0)
                            {
                                // Freeze attacks never cost a heart: they slow the aircraft, which is its own kind of trouble.
                                p.ChilledTime = 2.4f;
                                Events.Add(SimEventType.PlayerChilled, p.X, p.Y, 0f, 2.4f, k);
                                Bullets.RemoveAt(i);
                            }
                            else
                            {
                                // A hit clears the bullets around the aircraft (this one included) and compacts the pool, so the
                                // index is only trusted again after checking it still names the same bullet.
                                int hitId = b.id;
                                HurtPlayer(p, b.x, b.y);
                                if (i < Bullets.Count && bullets[i].id == hitId) Bullets.RemoveAt(i);
                                if (i > Bullets.Count) i = Bullets.Count;
                            }
                            vulnerable = p.IsVulnerable;
                        }
                        continue;
                    }
                    // Graze: one reward per bullet per player.
                    if ((b.grazeMask & bit) == 0 && !p.ZenActive)
                    {
                        b.grazeMask |= bit;
                        p.Grazes++;
                        p.GrazeFlash = 0.15f;
                        AddZen(p, 0.8f * Diff.GrazeZenMul);
                        p.Score += (long)(20 * Diff.ScoreMul);
                        Events.Add(SimEventType.Graze, b.x, b.y, 0f, 0f, k);
                    }
                }

                // Body contact with enemies.
                for (int i = 0; i < Enemies.Count; i++)
                {
                    Enemy e = Enemies[i];
                    if (!e.Alive || e.Phase < 0.5f) continue;
                    if ((e.Def.Flags & (EnemyFlags.NoContactDamage | EnemyFlags.Friendly)) != 0) continue;
                    float r = e.Radius * 0.8f + p.HitboxRadius + 0.08f;
                    if (MathX.Sqr(e.X - p.X) + MathX.Sqr(e.Y - p.Y) > r * r) continue;
                    if (p.SpecialActive > 0f && p.Aircraft.SpecialAbility == AircraftSpecial.PhoenixAscension)
                    {
                        if (((Frame + e.Id) % 6) == 0) DamageEnemy(e, 18f * p.DamageMul, p, Element.Fire, ShotSource.Special, false);
                        continue;
                    }
                    if (!p.IsVulnerable) continue;
                    int guard = p.Mods.Int(Stat.CollisionGuard);
                    if (guard > 0)
                    {
                        // Bumper plating: the enemy takes the hit; the aircraft only flinches.
                        DamageEnemy(e, 45f * guard * p.DamageMul, p, Element.None, ShotSource.Core, false);
                        p.Invuln = MathX.Max(p.Invuln, 0.6f);
                        if (guard >= 2 || Rng.NextFloat() < 0.5f) continue;
                    }
                    HurtPlayer(p, e.X, e.Y);
                }
            }
        }

        /// <summary>Turns a hostile bullet into collectible energy (Zen purification).</summary>
        public void PurifyBullet(Player p, int bulletIndex)
        {
            ref EnemyBullet b = ref Bullets.Items[bulletIndex];
            if ((b.flags & BulletFlags.Unpurifiable) != 0) return;
            if (((b.id & 3) == 0)) Pickups.Spawn(PickupKind.Energy, b.x, b.y, 1, 0f, 0f, true);
            Stats.BulletsPurified++;
            Bullets.RemoveAt(bulletIndex);
        }

        /// <summary>Purifies every hostile bullet in a circle. Returns the count.</summary>
        public int PurifyCircle(Player p, float x, float y, float radius)
        {
            int n = 0;
            float r2 = radius * radius;
            for (int i = Bullets.Count - 1; i >= 0; i--)
            {
                ref EnemyBullet b = ref Bullets.Items[i];
                if (MathX.Sqr(b.x - x) + MathX.Sqr(b.y - y) > r2) continue;
                if ((b.flags & BulletFlags.Unpurifiable) != 0) continue;
                if (((b.id & 3) == 0)) Pickups.Spawn(PickupKind.Energy, b.x, b.y, 1, 0f, 0f, true);
                Bullets.RemoveAt(i);
                n++;
            }
            if (n > 0)
            {
                Stats.BulletsPurified += n;
                Events.Add(SimEventType.BulletsPurified, x, y, n, radius, p != null ? p.Index : 0);
            }
            return n;
        }

        // =========================================================================================
        //  Damage, healing, revival
        // =========================================================================================

        public void HurtPlayer(Player p, float fromX, float fromY)
        {
            if (!p.IsVulnerable) return;
            if (p.SpecialActive > 0f && (p.Aircraft.SpecialAbility == AircraftSpecial.PhoenixAscension || p.Aircraft.SpecialAbility == AircraftSpecial.RainbowDash)) return;

            p.NoHitTime = 0f;
            p.FireHeldTime = 0f;
            Combo = 0;
            if (p.Shields > 0)
            {
                p.Shields--;
                p.ShieldsLost++;
                p.Invuln = 1.0f;
                p.ShieldRegenTimer = p.ShieldRegenTime;
                Events.Add(SimEventType.PlayerShieldBreak, p.X, p.Y, 0f, 0f, p.Index, p.Shields);
                Events.Add(SimEventType.ScreenShake, p.X, p.Y, 0.25f);
                Bullets.ClearCircle(p.X, p.Y, 1.1f, false);
                ShieldEmitter.OnShieldBroken(this, p);
                return;
            }

            p.Hp--;
            p.HitsTaken++;
            Stats.DamageTaken++;
            if (BossActive) Stats.BossDamageTaken++;
            p.HitFlash = 0.4f;
            p.Invuln = p.HitImmunity;
            p.ShieldRegenTimer = p.ShieldRegenTime;
            Events.Add(SimEventType.PlayerHit, p.X, p.Y, 0f, 0f, p.Index, p.Hp);
            Events.Add(SimEventType.ScreenShake, p.X, p.Y, 0.6f);
            // Every hit clears the immediate area so one mistake never chains into a second.
            Bullets.ClearCircle(p.X, p.Y, Diff.HitClearsBullets ? 3.2f : 1.3f, false);

            if (p.Hp <= 0)
            {
                if (p.EmergencyCharges > 0)
                {
                    // Emergency recovery: survive with one heart and a bullet-clearing burst.
                    p.EmergencyCharges--;
                    p.Hp = 1;
                    p.Invuln = MathX.Max(p.Invuln, 3f);
                    PurifyCircle(p, p.X, p.Y, 6f);
                    Events.Add(SimEventType.Heal, p.X, p.Y, 0f, 0f, p.Index);
                    return;
                }
                p.Hp = 0;
                p.Down = true;
                p.ReviveProgress = 0f;
                p.ZenActive = false; p.ZenTime = 0f; p.ZenNovaTime = 0f;
                Events.Add(SimEventType.PlayerDown, p.X, p.Y, 0f, 0f, p.Index);
            }
        }

        public void HealPlayer(Player p, int amount)
        {
            if (p.Down || amount <= 0 || p.Hp >= p.MaxHp) return;
            p.Hp = Math.Min(p.MaxHp, p.Hp + amount);
            p.Healing += amount;
            Events.Add(SimEventType.Heal, p.X, p.Y, amount, 0f, p.Index);
        }

        public void RestoreShield(Player p, int pips)
        {
            if (p.Down || p.Shields >= p.MaxShields) { p.ShieldRegenTimer = p.ShieldRegenTime; return; }
            p.Shields = Math.Min(p.MaxShields, p.Shields + pips);
            p.ShieldRegenTimer = p.ShieldRegenTime;
            Events.Add(SimEventType.PlayerShieldRegen, p.X, p.Y, 0f, 0f, p.Index, p.Shields);
        }

        /// <summary>Advances the shield regeneration timer by a fraction of a full recharge (leech / bloom effects).</summary>
        public void RestoreShieldEnergy(Player p, float fraction)
        {
            if (p.Down || p.Shields >= p.MaxShields) return;
            p.ShieldRegenTimer -= p.ShieldRegenTime * fraction;
            if (p.ShieldRegenTimer <= 0f) RestoreShield(p, 1);
        }

        public void RevivePlayer(Player p)
        {
            if (!p.Down) return;
            p.Down = false;
            p.Hp = Math.Max(1, p.MaxHp / 2);
            p.Invuln = 3f;
            p.ReviveProgress = 0f;
            Events.Add(SimEventType.PlayerRevived, p.X, p.Y, 0f, 0f, p.Index);
        }

        // =========================================================================================
        //  Zen energy, XP and pickups
        // =========================================================================================

        public void AddZen(Player p, float amount) => AddZenRaw(p, amount * p.ZenGainMul);

        private void AddZenRaw(Player p, float amount)
        {
            if (p.ZenActive || p.Down) return;
            p.Zen = MathX.Min(100f, p.Zen + amount);
            if (p.Zen >= 100f && !p.ZenReadyAnnounced)
            {
                p.ZenReadyAnnounced = true;
                Events.Add(SimEventType.ZenReady, p.X, p.Y, 0f, 0f, p.Index);
            }
        }

        public void AddXp(Player p, float amount)
        {
            p.Xp += amount * p.XpMul;
            int guard = 0;
            while (p.Xp >= p.XpToNext && guard++ < 5)
            {
                p.Xp -= p.XpToNext;
                p.Level++;
                p.XpToNext = UpgradeSystem.XpForLevel(p.Level);
                p.PendingLevelUps++;
                Events.Add(SimEventType.LevelUp, p.X, p.Y, 0f, 0f, p.Index, p.Level);
            }
        }

        public void CollectPickup(Player p, ref Pickup pk)
        {
            Events.Add(SimEventType.PickupCollected, pk.x, pk.y, pk.value, 0f, p.Index, (int)pk.kind);
            switch (pk.kind)
            {
                case PickupKind.Xp:
                case PickupKind.XpBig:
                    ShareXp(p, pk.value);
                    p.Score += (long)(pk.value * 10 * Diff.ScoreMul);
                    break;
                case PickupKind.Energy:
                    ShareXp(p, pk.value * 0.5f);
                    AddZen(p, 0.25f);
                    break;
                case PickupKind.Coin:
                    p.CoinsCollected += pk.value;
                    p.Score += (long)(pk.value * 50 * Diff.ScoreMul);
                    break;
                case PickupKind.Heart:
                    if (p.Hp < p.MaxHp) HealPlayer(p, 1);
                    else
                    {
                        // Share with a hurt partner, otherwise convert into score.
                        Player other = OtherPlayer(p);
                        if (other != null && !other.Down && other.Hp < other.MaxHp) HealPlayer(other, 1); else p.Score += (long)(500 * Diff.ScoreMul);
                    }
                    break;
                case PickupKind.ShieldCell:
                    RestoreShield(p, 1);
                    break;
                case PickupKind.ZenOrange:
                    AddZen(p, 18f);
                    break;
                case PickupKind.Magnet:
                    Pickups.MagnetAllTime = 2.5f;
                    break;
                case PickupKind.Animal:
                    p.AnimalsRescued++;
                    Stats.AnimalsRescued++;
                    AddZen(p, 10f);
                    p.Score += (long)(1500 * Diff.ScoreMul);
                    Events.Add(SimEventType.AnimalRescued, pk.x, pk.y, 0f, 0f, p.Index);
                    break;
                case PickupKind.Bomb:
                    PurifyCircle(p, p.X, p.Y, 30f);
                    Events.Add(SimEventType.Flash, p.X, p.Y, 0.4f);
                    break;
                case PickupKind.SugarRush:
                    p.SpeedBoostTime = 6f;
                    break;
                case PickupKind.Fragment:
                    Stats.FragmentCollected = true;
                    p.Score += (long)(5000 * Diff.ScoreMul);
                    break;
            }
        }

        /// <summary>XP is shared in co-op so that neither player falls behind (each keeps their own upgrade choices).</summary>
        private void ShareXp(Player p, float amount)
        {
            if (Players.Length == 1) { AddXp(p, amount); return; }
            for (int i = 0; i < Players.Length; i++) AddXp(Players[i], amount * 0.75f);
        }

        public Player OtherPlayer(Player p)
        {
            if (Players.Length < 2) return null;
            return Players[p.Index == 0 ? 1 : 0];
        }

        // =========================================================================================
        //  Upgrade choices
        // =========================================================================================

        /// <summary>Opens the upgrade-card phase when any player has a pending level-up. Returns true when the sim is now paused.</summary>
        private bool OpenPendingChoices()
        {
            bool any = false;
            for (int i = 0; i < Players.Length; i++)
            {
                Player p = Players[i];
                if (p.Choices.Count > 0) { any = true; continue; }
                if (p.PendingLevelUps <= 0 || p.Down) continue;
                UpgradeSystem.RollChoices(this, p, 3);
                if (p.Choices.Count > 0) any = true; else p.PendingLevelUps = 0;
            }
            if (any) Phase = SimPhase.UpgradeChoice;
            return any;
        }

        /// <summary>Applies the chosen card. The simulation resumes once nobody has a card pending.</summary>
        public bool ChooseUpgrade(int playerIndex, int optionIndex)
        {
            if (playerIndex < 0 || playerIndex >= Players.Length) return false;
            Player p = Players[playerIndex];
            if (optionIndex < 0 || optionIndex >= p.Choices.Count) return false;
            UpgradeDef u = p.Choices[optionIndex];
            p.Choices.Clear();
            p.PendingLevelUps = Math.Max(0, p.PendingLevelUps - 1);
            UpgradeSystem.Apply(this, p, u);
            ResumeIfChoicesDone();
            return true;
        }

        public bool RerollUpgrades(int playerIndex)
        {
            if (playerIndex < 0 || playerIndex >= Players.Length) return false;
            Player p = Players[playerIndex];
            if (p.Choices.Count == 0 || p.RerollsLeft <= 0) return false;
            p.RerollsLeft--;
            UpgradeSystem.RollChoices(this, p, 3);
            return true;
        }

        private void ResumeIfChoicesDone()
        {
            for (int i = 0; i < Players.Length; i++)
            {
                Player p = Players[i];
                if (p.Choices.Count > 0) return;
                if (p.PendingLevelUps > 0 && !p.Down)
                {
                    UpgradeSystem.RollChoices(this, p, 3);
                    if (p.Choices.Count > 0) return;
                    p.PendingLevelUps = 0;
                }
            }
            if (Phase == SimPhase.UpgradeChoice) Phase = SimPhase.Playing;
        }

        // =========================================================================================
        //  Objectives
        // =========================================================================================

        private void CheckObjectives()
        {
            ObjectiveDef[] objs = World.Objectives;
            if (Config.Mode != GameMode.Campaign) return;
            for (int i = 0; i < objs.Length && i < Stats.ObjectivesDone.Length; i++)
            {
                ObjectiveDef o = objs[i];
                bool done;
                int grazes = 0, zen = 0, special = 0, coins = 0;
                for (int k = 0; k < Players.Length; k++) { grazes += Players[k].Grazes; zen += Players[k].ZenUses; special += Players[k].SpecialUses; coins += Players[k].CoinsCollected; }
                switch (o.Kind)
                {
                    case ObjectiveKind.RescueAnimals: done = Stats.AnimalsRescued >= o.Target; break;
                    case ObjectiveKind.GrazeCount: done = grazes >= o.Target; break;
                    case ObjectiveKind.UseZen: done = zen >= o.Target; break;
                    case ObjectiveKind.ComboReach: done = Stats.MaxCombo >= o.Target; break;
                    case ObjectiveKind.CollectCoins: done = coins >= o.Target; break;
                    case ObjectiveKind.DestroyTargets: done = Stats.TargetsDestroyed >= o.Target; break;
                    // The remaining kinds can only be judged at the end of the mission.
                    case ObjectiveKind.NoDamage: done = Finished && Phase == SimPhase.Victory && Stats.DamageTaken <= o.Target; break;
                    case ObjectiveKind.KillPercent: done = Finished && Phase == SimPhase.Victory && Stats.EnemiesSpawned > 0 && Stats.EnemiesKilled * 100f / Stats.EnemiesSpawned >= o.Target; break;
                    case ObjectiveKind.UnderTime: done = Finished && Phase == SimPhase.Victory && Stats.Time <= o.Target; break;
                    case ObjectiveKind.NoSpecial: done = Finished && Phase == SimPhase.Victory && special == 0; break;
                    default: done = false; break;
                }
                if (done && !Stats.ObjectivesDone[i])
                {
                    Stats.ObjectivesDone[i] = true;
                    Events.Add(SimEventType.ObjectiveComplete, 0f, 0f, 0f, 0f, i);
                    if (!Finished) for (int k = 0; k < Players.Length; k++) AddZen(Players[k], 20f);
                }
            }
        }
    }
}
