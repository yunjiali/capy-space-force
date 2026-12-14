using CapybaraZenForce.Sim;
using UnityEngine;

namespace CapybaraZenForce.Game
{
    public enum MissionState { Starting, Playing, Paused, ChoosingUpgrade, Ending, Results }

    /// <summary>
    /// Runs one mission: owns the simulation, advances it at a fixed 60 Hz regardless of the display rate,
    /// feeds it input, hands its events to the view, and at the end evaluates and banks the rewards.
    /// </summary>
    public sealed class MissionRunner : MonoBehaviour
    {
        public static MissionRunner Current { get; private set; }

        public GameApp App { get; private set; }
        public MissionRequest Request { get; private set; }
        public GameSim Sim { get; private set; }
        public GameView View { get; private set; }
        public MissionState State { get; private set; } = MissionState.Starting;
        public MissionReport Report { get; private set; }
        public string[] BossOrder { get; private set; } = System.Array.Empty<string>();

        /// <summary>Which player is choosing an upgrade right now (−1 = nobody).</summary>
        public int ChoosingPlayer { get; private set; } = -1;
        /// <summary>Simulation steps executed in the last rendered frame (performance overlay).</summary>
        public int StepsLastFrame { get; private set; }
        public double SimMilliseconds { get; private set; }

        private readonly InputFrame[] _inputs = new InputFrame[2];
        private readonly System.Diagnostics.Stopwatch _watch = new System.Diagnostics.Stopwatch();
        private float _accumulator;
        private float _endTimer;
        private bool _rewardsApplied;
        private MissionHints _hints;

        public void Begin(GameApp app, MissionRequest request)
        {
            Current = this;
            App = app;
            Request = request;
            Profile profile = app.Profile;
            ulong seed = request.Seed != 0 ? request.Seed : (ulong)System.DateTime.UtcNow.Ticks;

            string worldId = request.WorldId;
            string[] bosses = null;
            if (request.Mode == GameMode.BossRush)
            {
                RushSetDef set = RushSets.Get(request.RushSetId) ?? RushSets.All[0];
                bosses = RushSets.BossOrder(profile, set, seed, request.RushShuffle);
                BossOrder = bosses;
                BossDef first = bosses.Length > 0 ? Content.Boss(bosses[0]) : null;
                worldId = first != null ? first.WorldId : Content.Worlds[0].Id;
            }
            SimConfig config = Hangar.BuildConfig(profile, request.Mode, worldId, request.Difficulty, seed, request.Players, bosses, request.Modifiers, request.StartSegment);
            Sim = new GameSim(config);

            app.Input.AssignDevices(request.Players);
            View = new GameView(CameraRig.FindOrCreate(), config.BulletCapacity, config.ShotCapacity) { Audio = app.Audio };
            View.Bind(Sim, app.Settings);
            BeamSkinDef skin = Content.BeamSkin(profile.SelectedBeamSkin);
            for (int i = 0; i < Sim.Players.Length; i++) View.SetBeamSkin(i, skin != null ? skin.HueShift : 0f);
            app.Input.ScreenToWorld = View.Rig.ScreenToWorld;
            app.Input.AircraftWorld = AircraftWorld;
            app.Input.Enabled = true;
            _hints = new MissionHints(app, Sim);
            app.SettingsChanged += OnSettingsChanged;
            app.AppPaused += OnAppPaused;
            app.Input.ControllerLost += OnControllerLost;

            PrewarmAudio();
            app.Ui.Show("hud");
            View.Feedback = app.Ui.Feedback;
            State = MissionState.Playing;
            app.Audio.Play("ui_start_mission");
        }

        private void PrewarmAudio()
        {
            var ids = new System.Collections.Generic.List<string>
            {
                "enemy_hit", "enemy_kill_small", "enemy_kill_medium", "enemy_kill_large", "explosion_small", "explosion_medium", "explosion_large",
                "player_hit", "shield_break", "shield_regen", "graze", "pickup_xp", "pickup_coin", "pickup_energy", "pickup_heart", "level_up",
                "upgrade_chosen", "zen_ready", "zen_activate", "zen_end", "zen_ambience_loop", "boss_warning", "boss_intro", "boss_phase",
                "boss_telegraph", "boss_defeated", "hazard_warning", "hazard_active", "laser_charge", "laser_fire", "capy_ouch", "capy_happy",
                "bullet_purify", "chain_lightning", "freeze", "shatter", "combo_milestone", "special_ready",
            };
            for (int i = 0; i < Sim.Players.Length; i++)
            {
                Player p = Sim.Players[i];
                ids.Add(AudioManager.SpecialSound(p.Aircraft));
                if (p.Primary != null) ids.Add("shot_" + p.Primary.Def.Id);
                for (int b = 0; b < 8; b++)
                {
                    if (p.Primary == null || p.Primary.Def.Id != BeamId(b)) continue;
                    ids.Add(AudioManager.BeamSound((BeamType)b, "charge")); ids.Add(AudioManager.BeamSound((BeamType)b, "loop")); ids.Add(AudioManager.BeamSound((BeamType)b, "end"));
                }
            }
            ids.Add(AudioManager.BeamSound(BeamType.ZenNova, "loop"));
            App.Audio.Prewarm(ids);
        }

        private static string BeamId(int type)
        {
            switch (type)
            {
                case 0: return "solar_lance"; case 1: return "arc_lightning"; case 2: return "mystic_void"; case 3: return "frost_ray";
                case 4: return "verdant_pulse"; case 5: return "phoenix_inferno"; case 6: return "prism_needle"; default: return "zen_nova";
            }
        }

        private Vector2 AircraftWorld() => Sim != null ? new Vector2(Sim.Players[0].X, Sim.Players[0].Y) : Vector2.zero;

        private void OnSettingsChanged()
        {
            View?.ApplySettings(App.Settings);
            ApplyPlayerOptions();
        }

        /// <summary>
        /// The simulation copies each player's assistance when a mission starts; pass later changes on, so that
        /// switching auto-fire on from the pause menu works straight away. (Beginner protection sets the
        /// starting shields and therefore applies from the next mission.)
        /// </summary>
        private void ApplyPlayerOptions()
        {
            if (Sim == null) return;
            GameSettings s = App.Settings;
            for (int i = 0; i < Sim.Players.Length && i < s.Players.Length; i++)
            {
                PlayerSetup setup = Sim.Players[i].Setup;
                if (setup == null) continue;
                PlayerOptions o = s.Players[i];
                setup.AutoFire = o.AutoFire; setup.AutoZen = o.AutoZen; setup.AutoSpecial = o.AutoSpecial; setup.AimAssist = o.AimAssist;
                setup.TouchSensitivity = o.TouchSensitivity;
            }
        }

        private void OnAppPaused()
        {
            if (State == MissionState.Playing) Pause();
        }

        private void OnControllerLost(int player)
        {
            if (State == MissionState.Playing) Pause();
            App.Ui.Notify("Player " + (player + 1) + ": controller disconnected", true);
        }

        private void OnDestroy()
        {
            if (Current == this) Current = null;
            if (App != null)
            {
                App.SettingsChanged -= OnSettingsChanged;
                App.AppPaused -= OnAppPaused;
                if (App.Input != null) App.Input.ControllerLost -= OnControllerLost;
                if (App.Input != null) { App.Input.ScreenToWorld = null; App.Input.PointerOverUi = null; App.Input.AircraftWorld = null; }
                App.Audio?.StopAllLoops();
            }
            View?.Dispose();
            View = null;
        }

        // ---- flow control ----------------------------------------------------------------------------------------------
        public void Pause()
        {
            if (State != MissionState.Playing) return;
            State = MissionState.Paused;
            App.Audio.Play("ui_select");
            App.Ui.Push("pause");
        }

        public void Resume()
        {
            if (State != MissionState.Paused) return;
            State = MissionState.Playing;
            App.Ui.Pop("pause");
        }

        public void Restart()
        {
            App.StartMission(Request.Clone());
        }

        /// <summary>Leaves the mission without banking anything (pause menu → quit).</summary>
        public void Abandon()
        {
            App.Save();
            App.GoToMenu("main");
        }

        /// <summary>Survival / gauntlet: end the run now and keep what was earned (only offered between segments).</summary>
        public bool CanBank => Sim != null && (Sim.Config.Mode == GameMode.Survival || Sim.Config.Mode == GameMode.BossRush) && Sim.Director.SegmentBreak && !Sim.Finished;

        public void Bank()
        {
            if (!CanBank) return;
            Sim.BankRun();
            if (State == MissionState.Paused) { State = MissionState.Playing; App.Ui.Pop("pause"); }
        }

        public void ChooseUpgrade(int option)
        {
            if (State != MissionState.ChoosingUpgrade || ChoosingPlayer < 0) return;
            if (!Sim.ChooseUpgrade(ChoosingPlayer, option)) return;
            FlushEvents();
            AdvanceChoice();
        }

        public bool Reroll()
        {
            if (State != MissionState.ChoosingUpgrade || ChoosingPlayer < 0) return false;
            bool ok = Sim.RerollUpgrades(ChoosingPlayer);
            App.Audio.Play(ok ? "upgrade_reroll" : "ui_error");
            return ok;
        }

        private void AdvanceChoice()
        {
            ChoosingPlayer = -1;
            for (int i = 0; i < Sim.Players.Length; i++)
                if (Sim.Players[i].Choices.Count > 0) { ChoosingPlayer = i; break; }
            if (ChoosingPlayer >= 0)
            {
                if (State != MissionState.ChoosingUpgrade) { State = MissionState.ChoosingUpgrade; App.Ui.Push("upgrade"); }
                else App.Ui.Refresh("upgrade");
            }
            else if (State == MissionState.ChoosingUpgrade)
            {
                State = MissionState.Playing;
                App.Ui.Pop("upgrade");
            }
        }

        private void FlushEvents()
        {
            View.HandleEvents(Sim);
            Sim.Events.Clear();
        }

        // ---- frame loop ------------------------------------------------------------------------------------------------
        private void Update()
        {
            if (Sim == null) return;
            if (Platform.Current.OverlayActive && State == MissionState.Playing) Pause();
            if (App.Input.ConsumePause())
            {
                if (State == MissionState.Playing) Pause();
                else if (State == MissionState.Paused) Resume();
            }

            float dt = Time.unscaledDeltaTime;
            float cap = PresentationConfig.Active.maxFrameTime;
            if (dt > cap) dt = cap;                   // a long hitch must not turn into a burst of steps
            bool running = State == MissionState.Playing || State == MissionState.Ending;
            StepsLastFrame = 0;
            float viewDt = 0f;
            if (running)
            {
                float scale = Sim.TimeScale;
                viewDt = dt * scale;
                _accumulator += viewDt;
                _watch.Restart();
                while (_accumulator >= Field.Dt && StepsLastFrame < 4)
                {
                    _accumulator -= Field.Dt;
                    for (int i = 0; i < Sim.Players.Length; i++) _inputs[i] = App.Input.Sample(i);
                    Sim.Step(_inputs);
                    StepsLastFrame++;
                    FlushEvents();
                    if (Sim.Phase == SimPhase.UpgradeChoice) { AdvanceChoice(); break; }
                }
                if (_accumulator > Field.Dt * 4f) _accumulator = 0f;      // could not keep up: drop time rather than spiral
                _watch.Stop();
                SimMilliseconds = _watch.Elapsed.TotalMilliseconds;
                if (State == MissionState.Playing) _hints?.Tick(dt);

                if (Sim.Finished)
                {
                    if (State != MissionState.Ending) { State = MissionState.Ending; _endTimer = 0f; App.Input.Enabled = false; }
                    _endTimer += dt;
                    if (_endTimer > (Sim.Phase == SimPhase.Victory ? 3.2f : 2.4f)) Finish();
                }
            }
            View.Render(viewDt, dt);
        }

        private void Finish()
        {
            if (_rewardsApplied) return;
            _rewardsApplied = true;
            State = MissionState.Results;
            Report = Rewards.Evaluate(Sim, Request.Mode == GameMode.BossRush ? Request.RushSetId : null);
            Rewards.Apply(App.Profile, Report, Sim);
            for (int i = 0; i < Report.NewAchievements.Count; i++) Platform.Current.UnlockAchievement(Report.NewAchievements[i]);
            App.LastReport = Report;
            App.Save();
            App.Audio.StopAllLoops();
            App.Ui.Show(Report.Victory ? "victory" : "defeat");
        }
    }
}
