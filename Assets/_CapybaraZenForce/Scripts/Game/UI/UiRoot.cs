using System;
using System.Collections.Generic;
using CapybaraZenForce.Sim;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UIElements;

namespace CapybaraZenForce.Game
{
    /// <summary>
    /// The UI Toolkit host: one UIDocument for the whole game, a registry of screens by name, a base screen plus a
    /// stack of overlays (pause, upgrade selection, confirmations), a notification line and the scene-change fade.
    ///
    /// Screen names: loading, title, main, aircraft, pilot, hangar, equipment, weapons, worldmap, mission,
    /// difficulty, hud, upgrade, pause, settings, accessibility, victory, defeat, results, achievements, bosses,
    /// synergies, coop, survival, bossrush, credits, beamlab, stress.
    /// </summary>
    public sealed class UiRoot : MonoBehaviour
    {
        public GameApp App { get; private set; }
        public VisualElement Root { get; private set; }
        public UIDocument Document { get; private set; }
        public MenuStage Stage;
        /// <summary>The current HUD, if a mission is on screen.</summary>
        public IMissionFeedback Feedback => _feedback;
        public IMissionFeedback Hud;
        public bool Landscape { get; private set; }
        public string CurrentName => _base != null ? _base.Name : "";
        public UiScreen Top => _stack.Count > 0 ? _stack[_stack.Count - 1] : _base;

        private readonly Dictionary<string, Func<UiScreen>> _factories = new Dictionary<string, Func<UiScreen>>(40);
        private readonly List<UiScreen> _stack = new List<UiScreen>(4);
        private readonly List<string> _history = new List<string>(8);
        private UiScreen _base;
        private VisualElement _baseLayer, _overlayLayer, _noteLayer, _fade;
        private Label _note;
        private PanelSettings _panel;
        private FeedbackProxy _feedback;
        private float _noteTime, _fadeTarget, _fadeValue = 1f, _quietUntil;
        private int _lastW, _lastH;

        private sealed class FeedbackProxy : IMissionFeedback
        {
            public UiRoot Owner;
            public void Banner(string title, string subtitle, float seconds, int style) => Owner.Hud?.Banner(title, subtitle, seconds, style);
            public void Toast(string text, int style) => Owner.Hud?.Toast(text, style);
            public void ScreenFlash(Color colour, float strength) => Owner.Hud?.ScreenFlash(colour, strength);
        }

        public void Initialise(GameApp app)
        {
            App = app;
            _feedback = new FeedbackProxy { Owner = this };
            EnsureEventSystem();

            _panel = Resources.Load<PanelSettings>("UI/CzfPanel");
            if (_panel == null)
            {
                // No Editor-authored panel asset: build one at run time from the theme in Resources.
                _panel = ScriptableObject.CreateInstance<PanelSettings>();
                _panel.name = "CzfPanel (runtime)";
                _panel.themeStyleSheet = Resources.Load<ThemeStyleSheet>("UI/CzfTheme");
            }
            _panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            _panel.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            _panel.sortingOrder = 10;

            Document = gameObject.AddComponent<UIDocument>();
            Document.panelSettings = _panel;
            Root = Document.rootVisualElement;
            Root.AddToClassList("czf-root");
            StyleSheet sheet = Resources.Load<StyleSheet>("UI/Czf");
            if (sheet != null && !Root.styleSheets.Contains(sheet)) Root.styleSheets.Add(sheet);
            Root.pickingMode = PickingMode.Ignore;

            _baseLayer = Layer("base");
            _overlayLayer = Layer("overlay");
            _noteLayer = Layer("notes");
            _noteLayer.pickingMode = PickingMode.Ignore;
            _note = UiKit.Text("", "czf-toast czf-toast--good");
            _note.style.alignSelf = Align.Center;
            _note.style.marginTop = 40;
            _note.style.display = DisplayStyle.None;
            _noteLayer.Add(_note);
            _fade = new VisualElement();
            _fade.AddToClassList("czf-fade");
            _fade.pickingMode = PickingMode.Ignore;
            Root.Add(_fade);

            UiScreens.RegisterAll(this);
            UpdateOrientation(true);
        }

        private VisualElement Layer(string layerName)
        {
            VisualElement l = new VisualElement { name = layerName };
            l.AddToClassList("czf-layer");
            l.pickingMode = PickingMode.Ignore;
            Root.Add(l);
            return l;
        }

        private void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            GameObject go = new GameObject("EventSystem");
            go.transform.SetParent(transform, false);
            go.AddComponent<EventSystem>();
            InputSystemUIInputModule module = go.AddComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();
        }

        public void ApplySettings(GameSettings s)
        {
            if (Root == null) return;
            Root.EnableInClassList("large-text", s.LargeText);
            Root.EnableInClassList("left-handed", s.LeftHandedTouch);
        }

        private void UpdateOrientation(bool force)
        {
            int w = Screen.width, h = Screen.height;
            if (!force && w == _lastW && h == _lastH) return;
            _lastW = w; _lastH = h;
            bool was = Landscape;
            Landscape = w > h;
            _panel.referenceResolution = Landscape ? new Vector2Int(1920, 1080) : new Vector2Int(1080, 1920);
            _panel.match = Landscape ? 1f : 0f;
            Root.EnableInClassList("landscape", Landscape);
            Root.EnableInClassList("portrait", !Landscape);
            if (force || was == Landscape) return;
            // The display turned: rebuild the screens that chose their layout when they were built. Bottom first,
            // so that the top screen ends up holding the focus.
            _quietUntil = Time.unscaledTime + 0.25f;
            if (_base != null && _base.RebuildsOnOrientationChange) _base.Refresh();
            for (int i = 0; i < _stack.Count; i++) if (_stack[i].RebuildsOnOrientationChange) _stack[i].Refresh();
        }

        // ---- registry + navigation -------------------------------------------------------------------------------------
        public void Register(string screenName, Func<UiScreen> factory) => _factories[screenName] = factory;
        public bool IsRegistered(string screenName) => _factories.ContainsKey(screenName);
        public IEnumerable<string> RegisteredNames => _factories.Keys;

        private UiScreen Create(string screenName)
        {
            UiScreen s = _factories.TryGetValue(screenName, out Func<UiScreen> f) ? f() : new MissingScreen();
            s.Name = screenName; s.App = App; s.Ui = this;
            s.Root = new VisualElement { name = screenName };
            s.Root.AddToClassList("czf-screen");
            s.Root.AddToClassList("czf-layer");
            try { s.Build(); }
            catch (Exception e)
            {
                Debug.LogError("[CAPYBARA Space Force] Screen '" + screenName + "' failed to build: " + e);
                s.Root.Clear();
                s.Root.Add(UiKit.Text("Something went wrong opening this screen.", "czf-heading"));
                s.Root.Add(UiKit.Button(this, "Back to the main menu", () => App.GoToMenu("main"), "czf-button--primary"));
            }
            return s;
        }

        /// <summary>Replaces the base screen (and closes every overlay).</summary>
        public void Show(string screenName)
        {
            CloseAll();
            _quietUntil = Time.unscaledTime + 0.25f;
            _base = Create(screenName);
            _baseLayer.Add(_base.Root);
            _base.OnShow();
            _base.FirstFocus?.Focus();
            if (_history.Count == 0 || _history[_history.Count - 1] != screenName) _history.Add(screenName);
            if (_history.Count > 12) _history.RemoveAt(0);
        }

        /// <summary>Opens an overlay on top of the current screen.</summary>
        public UiScreen Push(string screenName)
        {
            _quietUntil = Time.unscaledTime + 0.25f;
            UiScreen s = Create(screenName);
            _stack.Add(s);
            _overlayLayer.Add(s.Root);
            s.OnShow();
            s.FirstFocus?.Focus();
            return s;
        }

        public void Pop(string screenName = null)
        {
            for (int i = _stack.Count - 1; i >= 0; i--)
            {
                if (screenName != null && _stack[i].Name != screenName) continue;
                UiScreen s = _stack[i];
                _stack.RemoveAt(i);
                s.OnHide();
                s.Root.RemoveFromHierarchy();
                break;
            }
            Top?.FirstFocus?.Focus();
        }

        public void Refresh(string screenName = null)
        {
            _quietUntil = Time.unscaledTime + 0.25f;
            for (int i = 0; i < _stack.Count; i++) if (screenName == null || _stack[i].Name == screenName) _stack[i].Refresh();
            if (_base != null && (screenName == null || _base.Name == screenName)) _base.Refresh();
        }

        private void CloseAll()
        {
            for (int i = _stack.Count - 1; i >= 0; i--) { _stack[i].OnHide(); _stack[i].Root.RemoveFromHierarchy(); }
            _stack.Clear();
            if (_base != null) { _base.OnHide(); _base.Root.RemoveFromHierarchy(); _base = null; }
            Hud = null;
        }

        /// <summary>Back / cancel: the top screen decides; otherwise return to the previous base screen.</summary>
        public void Back()
        {
            UiScreen top = Top;
            if (top == null) return;
            PlayUi("ui_back");
            if (top.OnBack()) return;
            if (_stack.Count > 0) { Pop(); return; }
            if (_history.Count >= 2)
            {
                _history.RemoveAt(_history.Count - 1);
                string previous = _history[_history.Count - 1];
                _history.RemoveAt(_history.Count - 1);
                Show(previous);
            }
        }

        public void ClearHistory() => _history.Clear();

        /// <summary>A short message at the top of the screen ("Not enough Orange Coins", "Progress saved").</summary>
        public void Notify(string text, bool warning = false)
        {
            _note.text = text;
            _note.EnableInClassList("czf-toast--warn", warning);
            _note.EnableInClassList("czf-toast--good", !warning);
            _note.style.display = DisplayStyle.Flex;
            _noteTime = 2.6f;
        }

        public void PlayUi(string id)
        {
            if (id == "ui_move" && Time.unscaledTime < _quietUntil) return;    // focus set by code, not by the player
            App?.Audio?.Play(id);
        }

        // ---- scene change fade -----------------------------------------------------------------------------------------
        public void BeginSceneChange() { _fadeTarget = 1f; _fadeValue = 1f; _fade.style.opacity = 1f; CloseAll(); }
        public void EndSceneChange() { _fadeTarget = 0f; }

        private void Update()
        {
            if (Root == null) return;
            UpdateOrientation(false);
            float dt = Time.unscaledDeltaTime;
            _fadeValue = Mathf.MoveTowards(_fadeValue, _fadeTarget, dt * 2.5f);
            _fade.style.opacity = _fadeValue;
            _fade.style.display = _fadeValue > 0.001f ? DisplayStyle.Flex : DisplayStyle.None;
            if (_noteTime > 0f)
            {
                _noteTime -= dt;
                _note.style.opacity = Mathf.Clamp01(_noteTime * 2f);
                if (_noteTime <= 0f) _note.style.display = DisplayStyle.None;
            }

            _base?.Tick(dt);
            for (int i = 0; i < _stack.Count; i++) _stack[i].Tick(dt);

            Keyboard kb = Keyboard.current;
            Gamepad pad = Gamepad.current;
            bool back = (kb != null && kb.backspaceKey.wasPressedThisFrame) || (pad != null && pad.buttonEast.wasPressedThisFrame);
            // Escape is "back" in menus; during a mission it belongs to the pause action instead.
            if (kb != null && kb.escapeKey.wasPressedThisFrame && MissionRunner.Current == null) back = true;
            if (back) Back();
        }

        /// <summary>True when a screen-space point (pixels, bottom-left origin) is over an interactive UI element.</summary>
        public bool IsPointerOverUi(Vector2 screen)
        {
            if (Root == null || Root.panel == null) return false;
            Vector2 flipped = new Vector2(screen.x, Screen.height - screen.y);
            Vector2 panelPos = RuntimePanelUtils.ScreenToPanel(Root.panel, flipped);
            VisualElement hit = Root.panel.Pick(panelPos);
            while (hit != null)
            {
                if (hit is Button || hit.ClassListContains("czf-card") || hit is Slider || hit is Scroller) return true;
                hit = hit.parent;
            }
            return false;
        }
    }

    /// <summary>Registers every screen with the UI root. Core (mission) screens and menu screens live in separate files.</summary>
    public static partial class UiScreens
    {
        public static void RegisterAll(UiRoot ui)
        {
            RegisterCore(ui);
            RegisterMenus(ui);
            RegisterLabs(ui);
        }

        static partial void RegisterCore(UiRoot ui);
        static partial void RegisterMenus(UiRoot ui);
        static partial void RegisterLabs(UiRoot ui);
    }
}
