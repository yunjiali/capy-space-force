using System;
using System.Globalization;
using CapybaraZenForce.Sim;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace CapybaraZenForce.Game
{
    /// <summary>
    /// Shared behaviour of the two option screens. Both work as a base screen in the menus and as an overlay on
    /// top of the pause menu; every change is applied at once and saved when the screen closes.
    /// </summary>
    public abstract class OptionsScreen : MenuScreen
    {
        /// <summary>True when the screen sits on top of another one (opened from the pause menu).</summary>
        protected bool Overlay;
        private bool _dirty;

        /// <summary>Title, background and the scrolling list every option goes into.</summary>
        protected VisualElement OptionsFrame(string title)
        {
            Overlay = IsOverlay;
            Root.AddToClassList(Overlay ? "czf-screen--solid" : "czf-screen--dim");
            if (!Overlay) Ui.Stage?.Hide();
            Root.Add(Text(title, "czf-heading"));
            return Scroll(Root).contentContainer;
        }

        /// <summary>Applies the settings now and remembers that they need saving.</summary>
        protected void Apply()
        {
            _dirty = true;
            App.ApplySettings();
            ApplyToMission();
        }

        protected void MarkChanged() => _dirty = true;

        /// <summary>
        /// The simulation copies each player's assistance when a mission starts; pass later changes on so that
        /// switching auto-fire on from the pause menu works straight away.
        /// </summary>
        private void ApplyToMission()
        {
            MissionRunner run = MissionRunner.Current;
            if (run == null || run.Sim == null) return;
            Player[] players = run.Sim.Players;
            for (int i = 0; i < players.Length && i < Settings.Players.Length; i++)
            {
                PlayerSetup setup = players[i].Setup;
                if (setup == null) continue;
                PlayerOptions o = Settings.Players[i];
                setup.AutoFire = o.AutoFire; setup.AutoZen = o.AutoZen; setup.AutoSpecial = o.AutoSpecial; setup.AimAssist = o.AimAssist;
                setup.TouchSensitivity = o.TouchSensitivity;
            }
        }

        private void Persist()
        {
            if (!_dirty) return;
            _dirty = false;
            App.Save();
        }

        /// <summary>
        /// Resuming with the Pause button closes the pause menu underneath; an option screen left on top of a
        /// running mission would hide it, so it closes as well. Returns true when the screen has just closed.
        /// </summary>
        protected bool CloseIfResumed()
        {
            if (!Overlay) return false;
            MissionRunner run = MissionRunner.Current;
            if (run == null || run.State != MissionState.Playing) return false;
            Ui.Pop(Name);
            return true;
        }

        public override void OnHide() => Persist();

        public override bool OnBack()
        {
            App.ApplySettings();
            Persist();
            return false;       // UiRoot closes the overlay, or returns to the previous screen
        }

        /// <summary>Puts a line of explanation under the label of a settings row.</summary>
        protected static VisualElement Explain(VisualElement row, string description)
        {
            if (string.IsNullOrEmpty(description) || row.childCount == 0) return row;
            VisualElement label = row[0];
            VisualElement column = El("czf-col");
            column.style.flexGrow = 1; column.style.flexShrink = 1; column.style.flexBasis = 0;
            column.style.marginRight = 12;
            row.Insert(0, column);
            column.Add(label);
            Label note = Text(description, "czf-small");
            note.style.marginBottom = 6;
            column.Add(note);
            return row;
        }
    }

    /// <summary>Sound, display, assistance for each player, controls with rebinding, and the reset of all progress.</summary>
    public sealed class SettingsScreen : OptionsScreen
    {
        private const float RebindTimeout = 8f;
        private static readonly string[] QualityNames = { "Automatic", "Low", "Medium", "High" };
        private static readonly string[] FrameRates = { "60 frames per second", "30 frames per second" };

        private InputActionRebindingExtensions.RebindingOperation _rebind;
        private InputAction _rebindAction;
        private int _rebindIndex = -1, _shownSeconds = -1, _devices = -1;
        private string _rebindPrevious;
        private bool _rebindGamepad, _rebindFinished, _confirmDelete;
        private float _rebindTime, _cooldown, _poll;
        private VisualElement _list, _footer, _prompt;
        private Button _accessibility;
        private Label _promptTitle, _promptWho, _promptHint;

        /// <summary>True from the moment a control waits for its new key until the list has been rebuilt.</summary>
        private bool Busy => _rebind != null || _rebindFinished || _cooldown > 0f;

        protected override void BuildMenu()
        {
            _list = OptionsFrame("Settings");
            _devices = DeviceState();
            GameSettings s = Settings;
            bool mission = MissionRunner.Current != null;

            VisualElement sound = Section(_list, "Sound");
            VisualElement master = UiKit.SliderRow(Ui, "Master volume", s.MasterVolume, 0f, 1f, v => { s.MasterVolume = v; Apply(); });
            sound.Add(master);
            sound.Add(UiKit.SliderRow(Ui, "Music", s.MusicVolume, 0f, 1f, v => { s.MusicVolume = v; Apply(); }));
            sound.Add(UiKit.SliderRow(Ui, "Sound effects", s.SfxVolume, 0f, 1f, v => { s.SfxVolume = v; Apply(); }));
            sound.Add(UiKit.SliderRow(Ui, "Menu sounds", s.UiVolume, 0f, 1f, v => { s.UiVolume = v; Apply(); }));
            FirstFocus = master.Q<Slider>();

            VisualElement display = Section(_list, "Display");
            Label qualityNote = null;
            VisualElement quality = UiKit.Choice(Ui, "Graphics quality", QualityNames, s.Quality + 1, i =>
            {
                s.Quality = i - 1;
                Apply();
                if (qualityNote != null) qualityNote.text = QualityNote();
            });
            Explain(quality, QualityNote());
            qualityNote = quality.Q<Label>(className: "czf-small");
            display.Add(quality);
            display.Add(Explain(UiKit.Choice(Ui, "Frame rate", FrameRates, s.TargetFrameRate <= 30 ? 1 : 0, i => { s.TargetFrameRate = i == 1 ? 30 : 60; Apply(); }),
                "30 frames per second is gentler on batteries and older devices."));
            if (!Application.isMobilePlatform && !Application.isConsolePlatform)
                display.Add(UiKit.Toggle(Ui, "Full screen", Screen.fullScreen, on => { s.Fullscreen = on; Screen.fullScreen = on; Apply(); }));

            VisualElement game = Section(_list, "Game");
            game.Add(Explain(UiKit.Toggle(Ui, "Vibration", s.Vibration, on => { s.Vibration = on; Apply(); }), "Gamepad rumble and phone vibration."));
            game.Add(Explain(UiKit.Toggle(Ui, "Tutorial hints", s.TutorialHints, on => { s.TutorialHints = on; Apply(); }), "Short tips while you are learning to fly."));
            game.Add(Explain(UiKit.Toggle(Ui, "Detailed upgrade statistics", s.DetailedStats, on => { s.DetailedStats = on; Apply(); }),
                "Upgrade cards also list their exact numbers."));

            Label intro = Text("Each player has their own assistance, so a grown-up and a child can play together comfortably.", "czf-small czf-centre");
            intro.style.marginTop = 10;
            _list.Add(intro);
            for (int i = 0; i < s.Players.Length; i++) PlayerSection(i, mission);
            ControlsSection();

            VisualElement more = Section(_list, "Accessibility");
            more.Add(Text("Reduced shake, flashes and particles, high-contrast bullets, colour-blind modes, large text and a left-handed touch layout.", "czf-small"));
            _accessibility = Keyed(Btn("Accessibility options", OpenAccessibility, "czf-button--small"), "accessibility");
            more.Add(_accessibility);

            if (!mission) ProgressSection();

            _footer = Footer();
            BackButton(_footer);
            BuildPrompt();
        }

        private string QualityNote() => Settings.Quality < 0
            ? "Automatic chooses the level that suits this device: " + QualityNames[Mathf.Clamp((int)App.ActiveQuality, 0, 2) + 1] + " at the moment."
            : "Lower levels use simpler effects and keep the game running smoothly.";

        private static string Factor(float v) => "×" + v.ToString("0.0", CultureInfo.InvariantCulture);
        private static string Plain(float v) => v.ToString("0.0", CultureInfo.InvariantCulture);

        // ---- assistance per player -------------------------------------------------------------------------------------
        private void PlayerSection(int slot, bool mission)
        {
            PlayerOptions o = Settings.Players[slot];
            VisualElement panel = Section(_list, slot == 0 ? "Player 1" : MenuKit.PlayerName(slot) + " (co-op partner)");
            panel.Add(Explain(UiKit.Toggle(Ui, "Auto-fire", o.AutoFire, on => { o.AutoFire = on; Apply(); }),
                "Your aircraft keeps firing by itself, so you only need to steer."));
            panel.Add(Explain(UiKit.Toggle(Ui, "Auto-Zen", o.AutoZen, on => { o.AutoZen = on; Apply(); }),
                "Starts Zen Mode for you once the meter is full: when danger is close, or after a few seconds."));
            panel.Add(Explain(UiKit.Toggle(Ui, "Auto-Special", o.AutoSpecial, on => { o.AutoSpecial = on; Apply(); }),
                "Uses your aircraft's Special by itself at a sensible moment."));
            panel.Add(Explain(UiKit.Toggle(Ui, "Aim assist", o.AimAssist, on => { o.AimAssist = on; Apply(); }),
                "Gently tilts your shots towards an enemy that is nearly straight ahead."));
            panel.Add(Explain(UiKit.Toggle(Ui, "Beginner protection", o.BeginnerProtection, on => { o.BeginnerProtection = on; Apply(); }),
                mission ? "One extra shield and a longer safe moment after every hit. Starts with your next mission."
                        : "One extra shield and a longer safe moment after every hit."));
            panel.Add(Explain(UiKit.SliderRow(Ui, "Stick sensitivity", o.StickSensitivity, 0.4f, 2.5f, v => { o.StickSensitivity = v; Apply(); }, Factor),
                "Lower values give finer control near the centre of the stick."));
            if (slot != 0) return;
            // Dragging a finger (or the mouse) steers player 1 only.
            panel.Add(Explain(UiKit.SliderRow(Ui, "Touch sensitivity", o.TouchSensitivity, 0.4f, 2.5f, v => { o.TouchSensitivity = v; Apply(); }, Factor),
                "How far the aircraft travels when you drag a finger or the mouse."));
            panel.Add(Explain(UiKit.SliderRow(Ui, "Finger offset", o.FingerOffset, 0f, 2.5f, v => { o.FingerOffset = v; Apply(); }, Plain),
                "How far above your finger the aircraft sits, so your hand does not hide it."));
        }

        // ---- controls --------------------------------------------------------------------------------------------------
        private static int DeviceState() => (Keyboard.current != null ? 1 : 0) + Gamepad.all.Count * 2;

        private void ControlsSection()
        {
            VisualElement panel = Section(_list, "Controls");
            InputHub input = App.Input;
            bool keyboard = Keyboard.current != null, pad = Gamepad.all.Count > 0;
            if (input == null || (!keyboard && !pad))
            {
                panel.Add(Text("On a touchscreen, drag anywhere to steer and use the Special and Zen buttons on the screen. Connect a keyboard or a gamepad to see and change its controls here.", "czf-small"));
                return;
            }
            panel.Add(Text("Choose a control, then press the key or button you would like to use for it.", "czf-small"));
            for (int i = 0; i < InputHub.MaxPlayers; i++)
            {
                InputHub.Slot slot = input.Slots[i];
                Label who = Text(MenuKit.PlayerName(i), "czf-text czf-gold");
                who.style.marginTop = 14;
                panel.Add(who);
                panel.Add(FixedRow("Move", slot.Move, keyboard, pad));
                panel.Add(BindingRow(i, "Fire", slot.Fire, keyboard, pad));
                panel.Add(BindingRow(i, "Special", slot.Special, keyboard, pad));
                panel.Add(BindingRow(i, "Zen Mode", slot.Zen, keyboard, pad));
                panel.Add(BindingRow(i, "Focus", slot.Focus, keyboard, pad));
                panel.Add(FixedRow("Pause", slot.Pause, keyboard, pad));
            }
            Label focus = Text("Focus slows your aircraft for precise flying and shows exactly where it can be hit.", "czf-small");
            focus.style.marginTop = 8;
            panel.Add(focus);
            panel.Add(Keyed(Btn("Reset controls", ResetControls, "czf-button--small"), "reset-controls"));
        }

        /// <summary>A control that cannot be changed (movement and Pause): its keys and buttons as text.</summary>
        private static VisualElement FixedRow(string label, InputAction action, bool keyboard, bool pad)
        {
            VisualElement row = El("czf-setting");
            Label l = Text(label, "czf-setting__label");
            l.style.marginRight = 16;
            row.Add(l);
            VisualElement values = El("czf-col");
            values.style.flexShrink = 1; values.style.alignItems = Align.FlexEnd;
            if (keyboard) values.Add(Text("Keyboard: " + Dash(Labels(action, false, 0)), "czf-small czf-right"));
            if (pad) values.Add(Text("Gamepad: " + Dash(Labels(action, true, 0)), "czf-small czf-right"));
            row.Add(values);
            return row;
        }

        private VisualElement BindingRow(int player, string label, InputAction action, bool keyboard, bool pad)
        {
            VisualElement row = El("czf-setting");
            Label l = Text(label, "czf-setting__label");
            l.style.marginRight = 16;
            row.Add(l);
            VisualElement buttons = El("czf-row");
            buttons.style.flexWrap = Wrap.Wrap; buttons.style.justifyContent = Justify.FlexEnd; buttons.style.flexShrink = 1;
            if (keyboard) buttons.Add(BindingButton(player, label, action, false));
            if (pad) buttons.Add(BindingButton(player, label, action, true));
            row.Add(buttons);
            return row;
        }

        private Button BindingButton(int player, string label, InputAction action, bool gamepad)
        {
            string key = "bind-" + player + "-" + action.name + (gamepad ? "-pad" : "-key");
            string text = (gamepad ? "Gamepad: " : "Keyboard: ") + InputHub.BindingLabel(action, gamepad);
            string also = Labels(action, gamepad, 1);       // further bindings of the same device that stay as they are
            if (also.Length > 0) text += " (also " + also + ")";
            Button b = Btn(text, () => StartRebind(player, label, action, gamepad, key), "czf-button--small");
            b.style.minWidth = 280;
            return Keyed(b, key);
        }

        private static string Dash(string s) => s.Length == 0 ? "—" : s;

        private static bool IsGamepadPath(string path) => path.StartsWith("<Gamepad>", StringComparison.Ordinal);

        /// <summary>
        /// The display names of an action's bindings for the keyboard or the gamepad, joined with "or", leaving out
        /// the first <paramref name="skip"/> and any binding that is switched off.
        /// </summary>
        private static string Labels(InputAction action, bool gamepad, int skip)
        {
            string s = "";
            int seen = 0;
            for (int i = 0; i < action.bindings.Count; i++)
            {
                InputBinding b = action.bindings[i];
                if (b.isPartOfComposite) continue;
                string path;
                if (b.isComposite) path = i + 1 < action.bindings.Count && action.bindings[i + 1].isPartOfComposite ? action.bindings[i + 1].effectivePath ?? "" : "";
                else path = b.effectivePath ?? "";
                if (path.Length == 0 || IsGamepadPath(path) != gamepad) continue;
                if (seen++ < skip) continue;
                string label = action.GetBindingDisplayString(i);
                if (string.IsNullOrEmpty(label)) continue;
                s = s.Length == 0 ? label : s + " or " + label;
            }
            return s;
        }

        /// <summary>The binding <see cref="InputHub.Rebind"/> changes: the first plain binding written for that kind of device.</summary>
        private static int RebindIndex(InputAction action, bool gamepad)
        {
            for (int i = 0; i < action.bindings.Count; i++)
            {
                InputBinding b = action.bindings[i];
                if (b.isComposite || b.isPartOfComposite) continue;
                if (IsGamepadPath(b.path ?? "") == gamepad) return i;
            }
            return -1;
        }

        private void BuildPrompt()
        {
            _prompt = new VisualElement();
            _prompt.AddToClassList("czf-layer");
            _prompt.style.backgroundColor = new Color(0.02f, 0.03f, 0.09f, 0.88f);
            _prompt.style.alignItems = Align.Center; _prompt.style.justifyContent = Justify.Center;
            _prompt.style.display = DisplayStyle.None;
            VisualElement panel = El("czf-panel czf-panel--accent");
            panel.style.maxWidth = 900;
            _promptTitle = Text("", "czf-heading");
            _promptWho = Text("", "czf-text czf-gold czf-centre");
            _promptHint = Text("", "czf-small czf-centre");
            _promptHint.style.marginTop = 12;
            panel.Add(_promptTitle); panel.Add(_promptWho); panel.Add(_promptHint);
            _prompt.Add(panel);
            Root.Add(_prompt);
        }

        private void StartRebind(int player, string label, InputAction action, bool gamepad, string key)
        {
            if (Busy || App.Input == null) return;
            FocusKey = key;
            _rebindAction = action; _rebindGamepad = gamepad;
            _rebindIndex = RebindIndex(action, gamepad);
            _rebindPrevious = _rebindIndex >= 0 ? action.bindings[_rebindIndex].overridePath : null;
            _rebindTime = 0f; _shownSeconds = -1; _rebindFinished = false;
            // The hub reports the end of the rebind (a new key, Escape, or our own time-out) through the callback.
            InputActionRebindingExtensions.RebindingOperation op = App.Input.Rebind(action, gamepad, () => { _rebind = null; _rebindFinished = true; });
            if (op != null && !_rebindFinished) _rebind = op;
            _list.SetEnabled(false);
            _footer.SetEnabled(false);
            _promptTitle.text = (gamepad ? "Press a gamepad button for " : "Press a key for ") + label;
            _promptWho.text = MenuKit.PlayerName(player);
            _promptHint.text = "";
            _prompt.style.display = DisplayStyle.Flex;
        }

        private void FinishRebind()
        {
            _rebindFinished = false;
            if (_prompt != null) _prompt.style.display = DisplayStyle.None;
            InputAction action = _rebindAction;
            _rebindAction = null;
            if (action != null && _rebindIndex >= 0 && _rebindIndex < action.bindings.Count)
            {
                // Each player's controls only listen to the keyboard and to gamepads; anything else (a mouse click,
                // or a key while a gamepad button was asked for) would leave the action without a working control.
                string now = action.bindings[_rebindIndex].effectivePath ?? "";
                bool fits = _rebindGamepad ? IsGamepadPath(now) : now.StartsWith("<Keyboard>", StringComparison.Ordinal);
                if (!fits)
                {
                    if (string.IsNullOrEmpty(_rebindPrevious)) action.RemoveBindingOverride(_rebindIndex);
                    else action.ApplyBindingOverride(_rebindIndex, _rebindPrevious);
                    Ui.Notify(_rebindGamepad ? "That was not a gamepad button, so nothing has changed." : "That was not a keyboard key, so nothing has changed.", true);
                }
            }
            if (App.Input != null) Settings.BindingOverrides = App.Input.SaveBindings();
            MarkChanged();
        }

        private void ResetControls()
        {
            if (Busy || App.Input == null) return;
            App.Input.ResetBindings();
            App.Input.AssignDevices(App.Input.ActivePlayers);      // puts back what sharing one keyboard switches off
            Settings.BindingOverrides = App.Input.SaveBindings();
            MarkChanged();
            Ui.Notify("The controls are back to their defaults.");
            FocusKey = "reset-controls";
            Refresh();
        }

        // ---- other sections --------------------------------------------------------------------------------------------
        private void OpenAccessibility()
        {
            if (Busy) return;
            FocusKey = "accessibility";
            if (!Overlay) { Go("accessibility"); return; }
            FirstFocus = _accessibility;       // where the focus returns to when the options close again
            Ui.Push("accessibility");
        }

        private void ProgressSection()
        {
            VisualElement panel = Section(_list, "Saved progress", _confirmDelete ? "czf-panel czf-panel--accent" : "czf-panel");
            if (!_confirmDelete)
            {
                panel.Add(Text("Starts the game afresh on this device. Your settings are kept.", "czf-small"));
                panel.Add(Keyed(Btn("Delete all progress", () => { _confirmDelete = true; FocusKey = "delete-keep"; Refresh(); }, "czf-button--danger czf-button--small"), "delete"));
                return;
            }
            panel.Add(Text("Delete everything?", "czf-text"));
            panel.Add(Text("Every aircraft, pilot, upgrade, record, Orange Coin and Zen Crystal saved on this device will be gone for good. This cannot be undone.", "czf-small"));
            VisualElement row = El("czf-row--wrap");
            row.Add(Keyed(Btn("Keep my progress", () => { _confirmDelete = false; FocusKey = "delete"; Refresh(); }, "czf-button--primary czf-button--small"), "delete-keep"));
            row.Add(Btn("Yes, delete everything", DeleteProgress, "czf-button--danger czf-button--small"));
            panel.Add(row);
        }

        private void DeleteProgress()
        {
            if (Busy) return;
            _confirmDelete = false;
            App.ResetProfile();
            MenuState.Reset();
            Ui.Notify("All progress has been deleted. Here is to a fresh start!");
            App.GoToMenu("main");
        }

        // ---- life cycle ------------------------------------------------------------------------------------------------
        public override void Tick(float dt)
        {
            if (CloseIfResumed()) return;
            if (_rebind != null)
            {
                _rebindTime += dt;
                int left = Mathf.CeilToInt(RebindTimeout - _rebindTime);
                if (left <= 0) _rebind.Cancel();
                else if (left != _shownSeconds)
                {
                    _shownSeconds = left;
                    _promptHint.text = (Keyboard.current != null ? "Press Escape to cancel, or simply wait " : "To cancel, simply wait ") + left + (left == 1 ? " second." : " seconds.");
                }
                return;
            }
            if (_rebindFinished)
            {
                FinishRebind();
                _cooldown = 0.3f;       // the key that was just chosen must not also press a button in the list
                return;
            }
            if (_cooldown > 0f)
            {
                _cooldown -= dt;
                if (_cooldown <= 0f) { _cooldown = 0f; Refresh(); }
                return;
            }
            base.Tick(dt);
            _poll += dt;
            if (_poll < 1f) return;
            _poll = 0f;
            if (DeviceState() != _devices) Refresh();       // a keyboard or gamepad was connected or removed
        }

        public override void OnHide()
        {
            if (_rebind != null) _rebind.Cancel();
            if (_rebindFinished) FinishRebind();
            _cooldown = 0f;
            base.OnHide();
        }

        public override bool OnBack()
        {
            if (Busy) return true;      // Escape only cancels the control that is waiting for a key
            if (_confirmDelete)
            {
                _confirmDelete = false;
                FocusKey = "delete";
                Refresh();
                return true;
            }
            return base.OnBack();
        }
    }

    /// <summary>Comfort and readability options, and a reminder of the help that is always switched on.</summary>
    public sealed class AccessibilityScreen : OptionsScreen
    {
        private static readonly string[] ColourModes = { "Off", "Outlines and shapes", "Outlines, shapes and alternative colours" };

        protected override void BuildMenu()
        {
            VisualElement list = OptionsFrame("Accessibility");
            GameSettings s = Settings;

            VisualElement comfort = Section(list, "Comfort");
            VisualElement shake = UiKit.Toggle(Ui, "Reduced screen shake", s.ReducedShake, on => { s.ReducedShake = on; Apply(); });
            comfort.Add(Explain(shake, "Keeps the camera still when things explode."));
            comfort.Add(Explain(UiKit.Toggle(Ui, "Reduced flashes", s.ReducedFlash, on => { s.ReducedFlash = on; Apply(); }),
                "Softens bright full-screen flashes."));
            comfort.Add(Explain(UiKit.Toggle(Ui, "Reduced particles", s.ReducedParticles, on => { s.ReducedParticles = on; Apply(); }),
                "Fewer and fainter sparks, so bullets are easier to follow."));
            FirstFocus = shake.Q<Button>();

            VisualElement reading = Section(list, "Readability");
            reading.Add(Explain(UiKit.Toggle(Ui, "High-contrast bullets", s.HighContrastBullets, on => { s.HighContrastBullets = on; Apply(); }),
                "Bolder hostile bullets on a darker background, with your own shots toned down."));
            VisualElement colour = UiKit.Choice(Ui, "Colour-blind mode", ColourModes, s.ColourBlindMode, i => { s.ColourBlindMode = i; Apply(); });
            Button mode = colour.Q<Button>();
            if (mode != null) { mode.style.flexShrink = 1; mode.style.maxWidth = Length.Percent(60); }
            reading.Add(Explain(colour, "Stronger outlines on hostile bullets and a marker that always shows where you can be hit. The alternative colours are orange, blue, white and magenta."));
            reading.Add(Explain(UiKit.Toggle(Ui, "Large text", s.LargeText, on => { s.LargeText = on; Apply(); }),
                "Bigger writing in menus and on buttons."));
            reading.Add(Explain(UiKit.Toggle(Ui, "Left-handed touch layout", s.LeftHandedTouch, on => { s.LeftHandedTouch = on; Apply(); }),
                "Moves the Special and Zen buttons to the left side of the screen."));

            VisualElement always = Section(list, "Always on", "czf-panel czf-panel--soft");
            always.Add(MenuKit.IconLine(IconKind.Tick, "Hostile bullets differ from your own shots by shape, outline and movement, never by colour alone."));
            always.Add(MenuKit.IconLine(IconKind.Tick, "Your aircraft can only be hit at its very centre; hold Focus to see the exact spot."));
            always.Add(MenuKit.IconLine(IconKind.Tick, "Every boss attack is announced before it fires and is followed by a moment to recover."));
            always.Add(MenuKit.IconLine(IconKind.Tick, "The game pauses by itself whenever you switch away from it."));
            always.Add(MenuKit.IconLine(IconKind.Tick, "Auto-fire starts switched on; each player's assistance lives in Settings."));

            BackButton(Footer());
        }

        public override void Tick(float dt)
        {
            if (CloseIfResumed()) return;
            base.Tick(dt);
        }
    }
}
