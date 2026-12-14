using System.Collections.Generic;
using CapybaraZenForce.Sim;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace CapybaraZenForce.Game
{
    /// <summary>
    /// Gathers player input from touch, mouse, keyboard and gamepads and turns it into the simulation's
    /// <see cref="InputFrame"/>s. One action map per player; bindings can be remapped and are saved in the
    /// profile as Input System override JSON.
    ///
    /// Touch and mouse use relative dragging: the aircraft moves by the distance the finger moved, so the
    /// finger never has to cover the aircraft. On-screen Special / Zen buttons report through
    /// <see cref="PressVirtual"/>.
    /// </summary>
    public sealed class InputHub
    {
        public const int MaxPlayers = 2;

        public sealed class Slot
        {
            public InputActionMap Map;
            public InputAction Move, Fire, Special, Zen, Focus, Pause;
            public bool SpecialLatch, ZenLatch;      // virtual (on-screen) buttons, consumed once per step
            public bool VirtualFire, VirtualFocus;
            public string DeviceLabel = "";
        }

        public readonly Slot[] Slots = new Slot[MaxPlayers];

        /// <summary>World-units-per-step drag accumulated since the last simulation step (player 1 only).</summary>
        private Vector2 _dragWorld;
        private bool _dragging;
        private Vector2 _lastPointer;
        private int _pointerId = -1;
        private bool _pausePressed;

        /// <summary>Converts screen pixels to gameplay-plane units; supplied by the mission view.</summary>
        public System.Func<Vector2, Vector2> ScreenToWorld;
        /// <summary>Returns true when the pointer is over interactive UI (HUD buttons), so dragging must not start.</summary>
        public System.Func<Vector2, bool> PointerOverUi;
        public float[] StickSensitivity = { 1f, 1f };
        public bool Enabled = true;

        /// <summary>Where player 1's aircraft is on the gameplay plane; supplied by the mission (finger offset).</summary>
        public System.Func<Vector2> AircraftWorld;
        /// <summary>
        /// How far above a finger the aircraft should sit when the finger lands on it, in world units (0 = off).
        /// Steering is a relative drag, so the finger normally never covers the aircraft; this only helps when
        /// a touch starts on top of it. Touch only: a mouse pointer hides nothing.
        /// </summary>
        public float FingerOffset;
        /// <summary>Player 1's touch sensitivity (the simulation scales drags by it; the finger-offset slide allows for that).</summary>
        public float TouchSensitivity = 1f;
        private float _liftTime;                 // seconds left of the slide out from under a finger
        private const float LiftSeconds = 0.4f, LiftSpeed = 9f;
        private const int MouseId = 1000;
        /// <summary>What <see cref="BindingLabel"/> returns for an action without a binding on that device.</summary>
        public const string NoBinding = "—";

        /// <summary>Raised when a gamepad in use was disconnected (the mission pauses and says so).</summary>
        public event System.Action<int> ControllerLost;
        /// <summary>Raised when the set of connected gamepads changed in any way (menus refresh their device labels).</summary>
        public event System.Action DevicesChanged;
        public int ActivePlayers { get; private set; } = 1;

        public InputHub()
        {
            for (int i = 0; i < MaxPlayers; i++) Slots[i] = Build(i);
            AssignDevices(1);
            InputSystem.onDeviceChange += OnDeviceChange;
        }

        private void OnDeviceChange(InputDevice device, InputDeviceChange change)
        {
            if (!(device is Gamepad)) return;
            if (change != InputDeviceChange.Added && change != InputDeviceChange.Removed && change != InputDeviceChange.Disconnected && change != InputDeviceChange.Reconnected) return;
            int lost = -1;
            if (change == InputDeviceChange.Removed || change == InputDeviceChange.Disconnected)
            {
                for (int i = 0; i < ActivePlayers; i++)
                {
                    var devices = Slots[i].Map.devices;
                    if (!devices.HasValue) continue;
                    // A lone player also has the keyboard, so only a co-op player who was on this pad is stranded.
                    for (int k = 0; k < devices.Value.Count; k++)
                        if (devices.Value[k] == device && (ActivePlayers > 1 || Keyboard.current == null)) lost = i;
                }
            }
            AssignDevices(ActivePlayers);
            DevicesChanged?.Invoke();
            if (lost >= 0) ControllerLost?.Invoke(lost);
        }

        private static Slot Build(int player)
        {
            Slot s = new Slot();
            InputActionMap map = new InputActionMap("Player" + (player + 1));
            s.Map = map;
            s.Move = map.AddAction("Move", InputActionType.Value);
            s.Move.expectedControlType = "Vector2";
            if (player == 0)
            {
                s.Move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s").With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
                s.Move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow").With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            }
            else
            {
                s.Move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow").With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            }
            s.Move.AddBinding("<Gamepad>/leftStick");
            s.Move.AddBinding("<Gamepad>/dpad");

            s.Fire = map.AddAction("Fire", InputActionType.Button);
            s.Fire.AddBinding(player == 0 ? "<Keyboard>/space" : "<Keyboard>/rightCtrl");
            s.Fire.AddBinding("<Gamepad>/buttonSouth");
            s.Fire.AddBinding("<Gamepad>/rightTrigger");

            s.Special = map.AddAction("Special", InputActionType.Button);
            s.Special.AddBinding(player == 0 ? "<Keyboard>/e" : "<Keyboard>/rightShift");
            s.Special.AddBinding("<Gamepad>/buttonWest");
            s.Special.AddBinding("<Gamepad>/rightShoulder");

            s.Zen = map.AddAction("Zen", InputActionType.Button);
            s.Zen.AddBinding(player == 0 ? "<Keyboard>/q" : "<Keyboard>/enter");
            s.Zen.AddBinding("<Gamepad>/buttonNorth");
            s.Zen.AddBinding("<Gamepad>/leftShoulder");

            s.Focus = map.AddAction("Focus", InputActionType.Button);
            s.Focus.AddBinding(player == 0 ? "<Keyboard>/leftShift" : "<Keyboard>/slash");
            s.Focus.AddBinding("<Gamepad>/leftTrigger");

            s.Pause = map.AddAction("Pause", InputActionType.Button);
            s.Pause.AddBinding("<Keyboard>/escape");
            s.Pause.AddBinding("<Keyboard>/p");
            s.Pause.AddBinding("<Gamepad>/start");
            return s;
        }

        /// <summary>
        /// Shares the connected devices between the active players. One player: everything. Two players: each
        /// gamepad goes to one player in order; whoever has no gamepad keeps a half of the keyboard
        /// (player 1 WASD, player 2 arrow keys).
        /// </summary>
        public void AssignDevices(int players)
        {
            players = Mathf.Clamp(players, 1, MaxPlayers);
            ActivePlayers = players;
            var pads = Gamepad.all;
            Keyboard kb = Keyboard.current;
            for (int i = 0; i < MaxPlayers; i++)
            {
                Slot s = Slots[i];
                s.Map.Disable();
                if (i >= players) { s.DeviceLabel = ""; continue; }
                var devices = new List<InputDevice>(4);
                if (players == 1)
                {
                    if (kb != null) devices.Add(kb);
                    for (int k = 0; k < pads.Count; k++) devices.Add(pads[k]);
                    s.DeviceLabel = pads.Count > 0 ? "Keyboard or gamepad" : "Keyboard";
                }
                else
                {
                    // With one gamepad, player 2 takes it and player 1 stays on the keyboard; with two, one each.
                    int pad = pads.Count >= 2 ? i : (pads.Count == 1 && i == 1 ? 0 : -1);
                    if (pad >= 0) { devices.Add(pads[pad]); s.DeviceLabel = "Gamepad " + (pad + 1); }
                    else if (kb != null) { devices.Add(kb); s.DeviceLabel = i == 0 ? "Keyboard (WASD)" : "Keyboard (arrow keys)"; }
                }
                s.Map.devices = devices.ToArray();
                // Player 1's second (arrow key) move binding would clash with player 2 on a shared keyboard.
                if (i == 0)
                {
                    for (int part = 6; part <= 9; part++)
                    {
                        if (players > 1) s.Move.ApplyBindingOverride(part, "");
                        else s.Move.RemoveBindingOverride(part);
                    }
                }
                s.Map.Enable();
            }
        }

        // ---- rebinding -------------------------------------------------------------------------------------------------
        public string SaveBindings()
        {
            var d = new Dictionary<string, object>
            {
                { "p1", Slots[0].Map.SaveBindingOverridesAsJson() },
                { "p2", Slots[1].Map.SaveBindingOverridesAsJson() },
            };
            return MiniJson.Serialize(d);
        }

        public void LoadBindings(string json)
        {
            if (string.IsNullOrEmpty(json)) return;
            try
            {
                var d = MiniJson.Parse(json) as Dictionary<string, object>;
                if (d == null) return;
                if (d.TryGetValue("p1", out object a) && a is string sa && sa.Length > 0) Slots[0].Map.LoadBindingOverridesFromJson(sa);
                if (d.TryGetValue("p2", out object b) && b is string sb && sb.Length > 0) Slots[1].Map.LoadBindingOverridesFromJson(sb);
            }
            catch (System.Exception e) { Debug.LogWarning("[CAPYBARA Space Force] Saved key bindings could not be read and were ignored: " + e.Message); }
        }

        public void ResetBindings()
        {
            for (int i = 0; i < MaxPlayers; i++) Slots[i].Map.RemoveAllBindingOverrides();
        }

        /// <summary>Human-readable name of the first binding of an action for the given control scheme ("Space", "Button South" …).</summary>
        public static string BindingLabel(InputAction action, bool gamepad)
        {
            for (int i = 0; i < action.bindings.Count; i++)
            {
                InputBinding b = action.bindings[i];
                if (b.isComposite || b.isPartOfComposite) continue;
                string path = b.effectivePath ?? "";
                if (path.StartsWith("<Gamepad>") != gamepad) continue;
                return action.GetBindingDisplayString(i);
            }
            return NoBinding;
        }

        /// <summary>Starts an interactive rebind of the first keyboard (or gamepad) binding of an action.</summary>
        public InputActionRebindingExtensions.RebindingOperation Rebind(InputAction action, bool gamepad, System.Action done)
        {
            int index = -1;
            for (int i = 0; i < action.bindings.Count; i++)
            {
                InputBinding b = action.bindings[i];
                if (b.isComposite || b.isPartOfComposite) continue;
                if ((b.path ?? "").StartsWith("<Gamepad>") == gamepad) { index = i; break; }
            }
            if (index < 0) { done?.Invoke(); return null; }
            bool wasEnabled = action.actionMap.enabled;
            action.actionMap.Disable();
            var op = action.PerformInteractiveRebinding(index)
                .WithControlsExcluding("<Mouse>/position").WithControlsExcluding("<Mouse>/delta").WithControlsExcluding("<Pointer>/position")
                .WithCancelingThrough("<Keyboard>/escape")
                .OnMatchWaitForAnother(0.1f);
            op.OnComplete(o => { o.Dispose(); if (wasEnabled) action.actionMap.Enable(); done?.Invoke(); });
            op.OnCancel(o => { o.Dispose(); if (wasEnabled) action.actionMap.Enable(); done?.Invoke(); });
            op.Start();
            return op;
        }

        // ---- per-frame sampling ----------------------------------------------------------------------------------------
        public void PressVirtual(int player, bool special, bool zen)
        {
            Slot s = Slots[Mathf.Clamp(player, 0, MaxPlayers - 1)];
            if (special) s.SpecialLatch = true;
            if (zen) s.ZenLatch = true;
        }

        /// <summary>True once after any player pressed Pause.</summary>
        public bool ConsumePause()
        {
            bool p = _pausePressed;
            _pausePressed = false;
            return p;
        }

        /// <summary>Call once per rendered frame: tracks the pointer drag and latches button presses between simulation steps.</summary>
        public void Update()
        {
            for (int i = 0; i < MaxPlayers; i++)
            {
                Slot s = Slots[i];
                if (!s.Map.enabled) continue;
                if (s.Pause.WasPressedThisFrame()) _pausePressed = true;
                if (s.Special.WasPressedThisFrame()) s.SpecialLatch = true;
                if (s.Zen.WasPressedThisFrame()) s.ZenLatch = true;
            }
            UpdatePointer();
        }

        private void UpdatePointer()
        {
            if (!Enabled || ScreenToWorld == null) { _dragging = false; _pointerId = -1; _liftTime = 0f; return; }
            Vector2 pos = default; bool down = false; int id = -1;
            Touchscreen ts = Touchscreen.current;
            if (ts != null)
            {
                // Follow the first finger that went down outside the HUD; other fingers are for the buttons.
                for (int i = 0; i < ts.touches.Count; i++)
                {
                    TouchControl t = ts.touches[i];
                    if (!t.press.isPressed) continue;
                    int tid = t.touchId.ReadValue();
                    if (_pointerId >= 0 && tid != _pointerId) continue;
                    pos = t.position.ReadValue(); down = true; id = tid;
                    break;
                }
            }
            if (!down)
            {
                Mouse m = Mouse.current;
                if (m != null && m.leftButton.isPressed) { pos = m.position.ReadValue(); down = true; id = MouseId; }
            }
            if (!down) { _dragging = false; _pointerId = -1; _liftTime = 0f; return; }
            if (_pointerId != id)
            {
                if (PointerOverUi != null && PointerOverUi(pos)) return;       // a HUD button owns this press
                _pointerId = id; _lastPointer = pos; _dragging = true;
                _liftTime = 0f;
                if (id != MouseId && FingerOffset > 0.01f && AircraftWorld != null)
                {
                    // The finger landed on the aircraft (or just above it) and would hide it: slide the aircraft up.
                    Vector2 finger = ScreenToWorld(pos), craft = AircraftWorld();
                    if (Mathf.Abs(finger.x - craft.x) < 0.9f && craft.y - finger.y < FingerOffset && finger.y - craft.y < 1.1f) _liftTime = LiftSeconds;
                }
                return;
            }
            Vector2 a = ScreenToWorld(_lastPointer), b = ScreenToWorld(pos);
            _dragWorld += b - a;
            _lastPointer = pos;
            _dragging = true;
            if (_liftTime > 0f && AircraftWorld != null)
            {
                // Short and bounded, so it can never fight the player's own steering for long (or push for
                // ever against the top of the lane).
                float frame = Time.unscaledDeltaTime;
                _liftTime -= frame;
                float need = b.y + FingerOffset - AircraftWorld().y;
                if (need <= 0.02f) _liftTime = 0f;
                else _dragWorld.y += Mathf.Min(need, LiftSpeed * frame) / Mathf.Clamp(TouchSensitivity, 0.4f, 2.5f);
            }
        }

        /// <summary>Builds this simulation step's input for one player and clears the per-step latches.</summary>
        public InputFrame Sample(int player)
        {
            InputFrame f = default;
            if (!Enabled || player < 0 || player >= MaxPlayers) return f;
            Slot s = Slots[player];
            if (s.Map.enabled)
            {
                Vector2 m = s.Move.ReadValue<Vector2>();
                float k = Mathf.Clamp(StickSensitivity[player], 0.4f, 2.5f);
                // Sensitivity shapes the response curve: below 1 gives finer control near the centre.
                float mag = m.magnitude;
                if (mag > 1f) { m /= mag; mag = 1f; }
                if (mag > 0.001f) m *= Mathf.Pow(mag, 1f / k) / mag;
                f.moveX = m.x; f.moveY = m.y;
                f.fire = s.Fire.IsPressed() || s.VirtualFire;
                f.focus = s.Focus.IsPressed() || s.VirtualFocus;
            }
            f.special = s.SpecialLatch;
            f.zen = s.ZenLatch;
            s.SpecialLatch = false; s.ZenLatch = false;
            if (player == 0)
            {
                f.dragging = _dragging;
                f.dragX = _dragWorld.x; f.dragY = _dragWorld.y;
                _dragWorld = Vector2.zero;
            }
            return f;
        }

        public void Dispose()
        {
            InputSystem.onDeviceChange -= OnDeviceChange;
            for (int i = 0; i < MaxPlayers; i++) { Slots[i].Map.Disable(); Slots[i].Map.Dispose(); }
        }
    }
}
