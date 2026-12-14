using System;
using CapybaraZenForce.Sim;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CapybaraZenForce.Game
{
    /// <summary>Services owned by the application root: profile + save, settings, audio, input, UI and scene flow.</summary>
    public sealed partial class GameApp
    {
        public const string SceneBoot = "Boot", SceneMenu = "MainMenu", SceneHangar = "Hangar", SceneGameplay = "Gameplay",
                            SceneBeamLab = "BeamLab", SceneStress = "CombatStressTest";

        public Profile Profile { get; private set; }
        public ISaveStorage Storage { get; private set; }
        public LoadResult LastLoad { get; private set; }
        public GameSettings Settings => Profile.Settings;
        public AudioManager Audio { get; private set; }
        public InputHub Input { get; private set; }
        public UiRoot Ui { get; private set; }

        /// <summary>The run the gameplay scene should start (set by the menus).</summary>
        public MissionRequest PendingMission;
        /// <summary>The result of the most recent run (read by the results screen).</summary>
        public MissionReport LastReport;
        public MissionRequest LastMission;
        /// <summary>Which menu screen to open when the menu scene is entered next ("" = title).</summary>
        public string MenuTarget = "";

        public EntryMode CurrentMode { get; private set; }
        public QualityTier ActiveQuality { get; private set; } = QualityTier.High;
        public bool SaveFailed { get; private set; }

        private float _playClock;

        partial void Initialise()
        {
            Content.EnsureLoaded();
            Platform.Current.Initialise();
            Storage = Platform.Current.CreateSaveStorage();
            LoadProfile();
            RenderKit.Initialise();
            Input = new InputHub();
            Input.LoadBindings(Settings.BindingOverrides);
            Audio = gameObject.AddComponent<AudioManager>();
            Audio.Initialise();
            Ui = gameObject.AddComponent<UiRoot>();
            Ui.Initialise(this);
            ApplySettings();
#if !UNITY_EDITOR
            // Desktop players only: restore the saved window mode (phones and consoles are always full screen, and
            // a browser page must not jump to full screen on the visitor's first click).
            if (!Application.isMobilePlatform && !Application.isConsolePlatform && Application.platform != RuntimePlatform.WebGLPlayer
                && Screen.fullScreen != Settings.Fullscreen)
                Screen.fullScreen = Settings.Fullscreen;
#endif
        }

        // ---- profile ---------------------------------------------------------------------------------------------------
        public void LoadProfile()
        {
            try
            {
                LastLoad = SaveSystem.Load(Storage);
                Profile = LastLoad.Profile ?? new Profile();
            }
            catch (Exception e)
            {
                // Never lose the session to a save problem: start fresh in memory and say so in the UI.
                Debug.LogError("[CAPYBARA Space Force] Could not read the save file: " + e.Message);
                LastLoad = new LoadResult { Profile = new Profile(), Status = LoadStatus.ResetAfterCorruption, Message = e.Message };
                Profile = LastLoad.Profile;
            }
        }

        public bool Save()
        {
            try
            {
                Profile.PlaySeconds += _playClock; _playClock = 0f;
                SaveFailed = !SaveSystem.Save(Storage, Profile);
            }
            catch (Exception e)
            {
                Debug.LogError("[CAPYBARA Space Force] Could not write the save file: " + e.Message);
                SaveFailed = true;
            }
            return !SaveFailed;
        }

        /// <summary>Deletes all progress (settings screen, behind a confirmation).</summary>
        public void ResetProfile()
        {
            GameSettings keep = Profile.Settings;
            Profile = new Profile();
            CopySettings(keep, Profile.Settings);
            Save();
        }

        private static void CopySettings(GameSettings a, GameSettings b)
        {
            b.MasterVolume = a.MasterVolume; b.MusicVolume = a.MusicVolume; b.SfxVolume = a.SfxVolume; b.UiVolume = a.UiVolume;
            b.Quality = a.Quality; b.TargetFrameRate = a.TargetFrameRate; b.ReducedShake = a.ReducedShake; b.ReducedFlash = a.ReducedFlash;
            b.ReducedParticles = a.ReducedParticles; b.HighContrastBullets = a.HighContrastBullets; b.ColourBlindMode = a.ColourBlindMode;
            b.LargeText = a.LargeText; b.Vibration = a.Vibration; b.TutorialHints = a.TutorialHints; b.DetailedStats = a.DetailedStats;
            b.LeftHandedTouch = a.LeftHandedTouch; b.LastDifficulty = a.LastDifficulty; b.Fullscreen = a.Fullscreen; b.BindingOverrides = a.BindingOverrides;
            for (int i = 0; i < a.Players.Length && i < b.Players.Length; i++)
            {
                // Assistance belongs to the people playing, not to the progress being wiped.
                PlayerOptions from = a.Players[i], to = b.Players[i];
                to.AutoFire = from.AutoFire; to.AutoZen = from.AutoZen; to.AutoSpecial = from.AutoSpecial; to.AimAssist = from.AimAssist;
                to.BeginnerProtection = from.BeginnerProtection; to.TouchSensitivity = from.TouchSensitivity;
                to.StickSensitivity = from.StickSensitivity; to.FingerOffset = from.FingerOffset;
            }
        }

        // ---- settings --------------------------------------------------------------------------------------------------
        /// <summary>Picks a quality tier for "automatic": phones and integrated graphics start lower.</summary>
        public static QualityTier DetectQuality()
        {
            int memory = SystemInfo.graphicsMemorySize;
            if (Application.isMobilePlatform) return memory >= 3000 && SystemInfo.processorCount >= 8 ? QualityTier.Medium : QualityTier.Low;
            if (memory > 0 && memory < 1500) return QualityTier.Low;
            if (memory > 0 && memory < 4000) return QualityTier.Medium;
            return QualityTier.High;
        }

        public void ApplySettings()
        {
            GameSettings s = Settings;
            ActiveQuality = s.Quality < 0 ? DetectQuality() : (QualityTier)Mathf.Clamp(s.Quality, 0, 2);
            RenderKit.GlowScale = PresentationConfig.Active.For(ActiveQuality).glowScale;
            RenderKit.ApplyQuality(ActiveQuality);
            // In a browser the page's own animation frames pace the game; forcing 60 there makes it stutter.
            bool browser = Application.platform == RuntimePlatform.WebGLPlayer;
            Application.targetFrameRate = s.TargetFrameRate <= 30 ? 30 : (browser ? -1 : 60);
            QualitySettings.vSyncCount = 0;
            Audio.ApplySettings(s);
            Input.StickSensitivity[0] = s.Players[0].StickSensitivity;
            Input.StickSensitivity[1] = s.Players[1].StickSensitivity;
            Input.TouchSensitivity = s.Players[0].TouchSensitivity;      // dragging steers player 1 only
            Input.FingerOffset = s.Players[0].FingerOffset;
            Ui.ApplySettings(s);
            PostFx.Apply(Camera.main);
            SettingsChanged?.Invoke();
        }

        /// <summary>Raised after settings were applied (views re-read their accessibility options).</summary>
        public event Action SettingsChanged;

        // ---- scene flow ------------------------------------------------------------------------------------------------
        public void GoTo(string scene)
        {
            Time.timeScale = 1f;
            Ui.BeginSceneChange();
            SceneManager.LoadScene(scene, LoadSceneMode.Single);
        }

        public void GoToMenu(string target = "main")
        {
            MenuTarget = target;
            GoTo(SceneMenu);
        }

        public void StartMission(MissionRequest request)
        {
            PendingMission = request;
            LastMission = request.Clone();
            Settings.LastDifficulty = (int)request.Difficulty;
            GoTo(SceneGameplay);
        }

        partial void OnEnterScene(EntryMode mode, SceneEntry entry)
        {
            CurrentMode = mode;
            Ui.EndSceneChange();
            switch (mode)
            {
                case EntryMode.Boot:
                    Ui.Show("loading");
                    break;
                case EntryMode.Menu:
                    entry.gameObject.AddComponent<MenuStage>().Initialise(this, false);
                    Audio.PlayMusic("menu");
                    Ui.Show(string.IsNullOrEmpty(MenuTarget) ? "title" : MenuTarget);
                    MenuTarget = "main";
                    break;
                case EntryMode.Hangar:
                    entry.gameObject.AddComponent<MenuStage>().Initialise(this, true);
                    Audio.PlayMusic("hangar");
                    Ui.Show("hangar");
                    break;
                case EntryMode.Gameplay:
                {
                    // A world scene opened directly in the Editor starts its own world; otherwise the menus chose the mission.
                    MissionRequest request = PendingMission;
                    if (request == null)
                    {
                        string world = !string.IsNullOrEmpty(entry.worldId) && Content.World(entry.worldId) != null ? entry.worldId : Content.Worlds[0].Id;
                        request = MissionRequest.Campaign(world, (Difficulty)Mathf.Clamp(entry.difficulty, 0, 3));
                        LastMission = request.Clone();
                    }
                    PendingMission = null;
                    entry.gameObject.AddComponent<MissionRunner>().Begin(this, request);
                    break;
                }
                case EntryMode.BeamLab:
                    entry.gameObject.AddComponent<BeamLabController>().Initialise(this);
                    break;
                case EntryMode.StressTest:
                    entry.gameObject.AddComponent<StressTestController>().Initialise(this);
                    break;
            }
        }

        private void Update()
        {
            _playClock += Time.unscaledDeltaTime;
            Platform.Current.Tick();
            Rumble.Tick();
            Input?.Update();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused && Profile != null) Save();
            if (paused) AppPaused?.Invoke();
        }

        private void OnApplicationFocus(bool focus)
        {
            if (!focus) AppPaused?.Invoke();
        }

        private void OnApplicationQuit()
        {
            if (Profile != null) Save();
            Rumble.StopNow();
            Platform.Current.Shutdown();
        }

        /// <summary>Raised when the application loses focus or is suspended (a running mission pauses itself).</summary>
        public event Action AppPaused;
    }
}
