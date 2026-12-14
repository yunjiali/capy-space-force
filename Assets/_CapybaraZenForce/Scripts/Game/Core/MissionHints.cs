using CapybaraZenForce.Sim;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CapybaraZenForce.Game
{
    /// <summary>
    /// "Tutorial help": a handful of short tips, each shown once as a HUD message the first time its situation
    /// comes up (steering, the Special, grazing, Zen Mode, focus, a lost shield or heart, the first boss). A
    /// tip that has been shown is remembered in the profile, so nobody is told twice; Settings can switch the
    /// tips off or bring them all back.
    ///
    /// The tips only watch the simulation; they never change it, so a mission plays the same with or without
    /// them.
    /// </summary>
    public sealed class MissionHints
    {
        /// <summary>Prefix of the tip flags kept in <see cref="Profile.Seen"/>.</summary>
        public const string Prefix = "hint_";

        private const float Gap = 7f;             // seconds between two tips, so they never pile up
        /// <summary>How many different tips exist.</summary>
        public const int Count = 7;

        private readonly GameApp _app;
        private readonly GameSim _sim;
        private float _quiet = 1.5f;              // time until the next tip may appear
        private int _hp, _shields;

        public MissionHints(GameApp app, GameSim sim)
        {
            _app = app;
            _sim = sim;
            Player p = sim.Players[0];
            _hp = p.Hp; _shields = p.Shields;
        }

        /// <summary>Forgets which tips were shown (Settings → "Show the hints again").</summary>
        public static void Reset(Profile profile)
        {
            profile.Seen.RemoveWhere(id => id.StartsWith(Prefix, System.StringComparison.Ordinal));
        }

        /// <summary>How many tips have not been shown yet.</summary>
        public static int Remaining(Profile profile)
        {
            int seen = 0;
            foreach (string id in profile.Seen) if (id.StartsWith(Prefix, System.StringComparison.Ordinal)) seen++;
            return Mathf.Max(0, Count - seen);
        }

        /// <summary>Call once per rendered frame while the mission is being played (not while paused).</summary>
        public void Tick(float dt)
        {
            if (!_app.Settings.TutorialHints || _sim.Finished) return;
            Player p = _sim.Players[0];
            bool lostHeart = p.Hp < _hp, lostShield = p.Shields < _shields;
            _hp = p.Hp; _shields = p.Shields;

            _quiet -= dt;
            if (_quiet > 0f) return;
            PlayerSetup setup = p.Setup;
            bool autoFire = setup == null || setup.AutoFire, autoSpecial = setup != null && setup.AutoSpecial, autoZen = setup != null && setup.AutoZen;
            bool touch = UsesTouch();
            bool coop = _sim.Players.Length > 1;
            InputHub.Slot slot = _app.Input.Slots[0];
            bool pad = !touch && UsesGamepad();

            if (Offer("move", true, touch
                    ? "Drag anywhere to steer. " + (autoFire ? "Your aircraft fires by itself." : "Hold the Fire button to shoot.")
                    : (coop ? "Steer clear of the bright bullets. " : (pad ? "Steer with the left stick. " : "Steer with W, A, S and D. "))
                      + (autoFire ? "Your aircraft fires by itself." : "Hold " + Key(slot.Fire, pad, coop, "Fire") + " to shoot."))) return;

            if (Offer("special", _sim.Time > 10f && p.SpecialCharges > 0 && p.SpecialActive <= 0f && _sim.Enemies.Count >= 3 && !autoSpecial,
                    "Your Special is ready. " + Press(slot.Special, touch, pad, coop, "Special") + " when things get busy.")) return;

            if (Offer("graze", p.Grazes > 0, "Close call! Slipping past bullets fills the Zen meter.")) return;

            if (Offer("zen", p.Zen >= 100f && !p.ZenActive && !autoZen,
                    "Zen Mode is charged. " + Press(slot.Zen, touch, pad, coop, "Zen") + " to become untouchable and unleash your ultimate.")) return;

            if (Offer("focus", !touch && _sim.Bullets.Count >= 30,
                    "Hold " + Key(slot.Focus, pad, coop, "Focus") + " to fly slowly and thread through tight gaps.")) return;

            if (Offer("hurt", lostHeart || lostShield, lostHeart
                    ? "Ouch! Pick up hearts to mend your aircraft. Shields come back by themselves."
                    : "Your shield took that one. Shields come back by themselves if you stay out of trouble.")) return;

            Offer("boss", _sim.Bosses.Count > 0, "Bosses show where they will strike. Watch for the warning shapes and move out of them.");
        }

        private bool Offer(string id, bool condition, string text)
        {
            if (!condition) return false;
            string key = Prefix + id;
            if (!_app.Profile.Seen.Add(key)) return false;
            _quiet = Gap;
            _app.Ui.Feedback.Toast(text, 0);
            return true;
        }

        private static bool UsesTouch() => Application.isMobilePlatform && Touchscreen.current != null && Gamepad.all.Count == 0;

        private static bool UsesGamepad()
        {
            Gamepad pad = Gamepad.current;
            if (pad == null) return false;
            Keyboard kb = Keyboard.current;
            return kb == null || pad.lastUpdateTime > kb.lastUpdateTime;
        }

        /// <summary>The name of the control to hold: the real binding for a lone player, a neutral phrase in co-op.</summary>
        private static string Key(InputAction action, bool pad, bool coop, string name)
        {
            if (coop) return "your " + name + " button";
            string label = InputHub.BindingLabel(action, pad);
            return label.Length > 0 && label != InputHub.NoBinding ? label : "the " + name + " button";
        }

        private static string Press(InputAction action, bool touch, bool pad, bool coop, string name)
        {
            if (touch) return "Tap the " + name + " button";
            return "Press " + Key(action, pad, coop, name);
        }
    }
}
