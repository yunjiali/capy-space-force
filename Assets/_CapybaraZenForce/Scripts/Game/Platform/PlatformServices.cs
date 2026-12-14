using CapybaraZenForce.Sim;
using UnityEngine;

namespace CapybaraZenForce.Game
{
    /// <summary>
    /// Everything the game asks of the platform it runs on. The core game only ever talks to this interface;
    /// store- or console-specific code (Steamworks, Google Play Games, Game Center, console SDKs) lives in
    /// separate assemblies outside this repository's core and registers itself with <see cref="Platform.Register"/>.
    /// The default implementation is fully offline: no account, no network, no data collection.
    /// </summary>
    public interface IPlatformServices
    {
        /// <summary>Short name for logs and the credits screen ("Offline", "Steam", …).</summary>
        string Name { get; }
        /// <summary>Called once at start-up, before the profile is loaded. Must not block and must not require sign-in.</summary>
        void Initialise();
        /// <summary>Called every frame (callback pumps of platform SDKs).</summary>
        void Tick();
        void Shutdown();

        /// <summary>Where the save file lives on this platform (user-scoped where the platform has users).</summary>
        ISaveStorage CreateSaveStorage();
        /// <summary>Mirrors an in-game achievement to the platform's own achievement system, if it has one.</summary>
        void UnlockAchievement(string achievementId);
        /// <summary>The platform user's display name, or null. Never required and never stored by the game.</summary>
        string UserDisplayName { get; }
        /// <summary>Whether the game may offer a "Quit" button (consoles and phones must not).</summary>
        bool CanQuit { get; }
        /// <summary>Whether touch is the primary input (shows the on-screen Special / Zen buttons larger, hides key hints).</summary>
        bool TouchFirst { get; }
        /// <summary>Whether the platform overlay is covering the game (the mission pauses while it is).</summary>
        bool OverlayActive { get; }
        /// <summary>Short haptic pulse (0..1), honouring the player's vibration setting upstream.</summary>
        void Vibrate(float strength, float seconds);
    }

    /// <summary>The offline default: local save file, no platform achievements, no user accounts.</summary>
    public sealed class OfflinePlatform : IPlatformServices
    {
        public string Name => "Offline";
        public void Initialise() { }
        public void Tick() { }
        public void Shutdown() { }
        public ISaveStorage CreateSaveStorage() => Application.platform == RuntimePlatform.WebGLPlayer
            ? (ISaveStorage)new PlayerPrefsSaveStorage()
            : new FileSaveStorage(Application.persistentDataPath);
        public void UnlockAchievement(string achievementId) { }
        public string UserDisplayName => null;
        public bool CanQuit => !Application.isMobilePlatform && !Application.isConsolePlatform && Application.platform != RuntimePlatform.WebGLPlayer;
        public bool TouchFirst => Application.isMobilePlatform;
        public bool OverlayActive => false;

        public void Vibrate(float strength, float seconds)
        {
#if UNITY_ANDROID || UNITY_IOS
            if (strength > 0.5f) Handheld.Vibrate();
#else
            UnityEngine.InputSystem.Gamepad pad = UnityEngine.InputSystem.Gamepad.current;
            if (pad == null) return;
            float s = Mathf.Clamp01(strength);
            pad.SetMotorSpeeds(s * 0.6f, s);
            Rumble.StopAfter(pad, Mathf.Clamp(seconds, 0.02f, 1f));
#endif
        }
    }

    /// <summary>
    /// Save storage for the browser build. A browser has no real file system: Unity keeps PlayerPrefs in the
    /// browser's own storage for the page, and writes them out when asked, which is all a small profile needs.
    /// Each save entry is one key. Progress stays in that browser on that device.
    /// </summary>
    public sealed class PlayerPrefsSaveStorage : ISaveStorage
    {
        private const string Prefix = "czf.save.";

        public bool Exists(string name) => PlayerPrefs.HasKey(Prefix + name);
        public string Read(string name) => PlayerPrefs.HasKey(Prefix + name) ? PlayerPrefs.GetString(Prefix + name) : null;

        public void WriteAtomic(string name, string text)
        {
            PlayerPrefs.SetString(Prefix + name, text);
            PlayerPrefs.Save();
        }

        public void Delete(string name)
        {
            if (!PlayerPrefs.HasKey(Prefix + name)) return;
            PlayerPrefs.DeleteKey(Prefix + name);
            PlayerPrefs.Save();
        }
    }

    /// <summary>Stops gamepad rumble after a delay without allocating a coroutine per pulse.</summary>
    internal static class Rumble
    {
        private static UnityEngine.InputSystem.Gamepad _pad;
        private static float _until;

        public static void StopAfter(UnityEngine.InputSystem.Gamepad pad, float seconds)
        {
            _pad = pad;
            _until = Time.unscaledTime + seconds;
        }

        public static void Tick()
        {
            if (_pad == null || Time.unscaledTime < _until) return;
            if (_pad.added) _pad.SetMotorSpeeds(0f, 0f);
            _pad = null;
        }

        public static void StopNow()
        {
            if (_pad != null && _pad.added) _pad.SetMotorSpeeds(0f, 0f);
            _pad = null;
        }
    }

    /// <summary>The active platform backend.</summary>
    public static class Platform
    {
        private static IPlatformServices _current;

        public static IPlatformServices Current => _current ?? (_current = new OfflinePlatform());

        /// <summary>
        /// Called by a platform assembly from a <c>[RuntimeInitializeOnLoadMethod(BeforeSceneLoad)]</c> method to
        /// replace the offline default. The game itself never references any platform SDK.
        /// </summary>
        public static void Register(IPlatformServices services)
        {
            if (services != null) _current = services;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { _current = null; }
    }
}
