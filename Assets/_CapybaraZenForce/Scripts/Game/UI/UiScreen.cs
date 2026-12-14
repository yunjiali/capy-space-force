using System;
using System.Collections.Generic;
using CapybaraZenForce.Sim;
using UnityEngine;
using UnityEngine.UIElements;

namespace CapybaraZenForce.Game
{
    /// <summary>
    /// Base class of every UI screen. A screen builds its element tree once in <see cref="Build"/>, may refresh
    /// it in <see cref="Refresh"/>, and receives <see cref="Tick"/> every frame while visible. Screens are built
    /// entirely in code (no UXML) on top of the shared style sheet, so they need no Editor-authored assets.
    /// </summary>
    public abstract class UiScreen
    {
        public string Name;
        public GameApp App;
        public UiRoot Ui;
        public VisualElement Root;
        /// <summary>The element that receives focus when the screen opens (gamepad / keyboard navigation).</summary>
        public Focusable FirstFocus;

        protected Profile Profile => App.Profile;
        protected GameSettings Settings => App.Settings;

        public abstract void Build();
        public virtual void OnShow() { }
        public virtual void OnHide() { }
        public virtual void Tick(float dt) { }
        /// <summary>Rebuilds the dynamic parts after data changed. The default rebuilds everything.</summary>
        public virtual void Refresh()
        {
            Root.Clear();
            FirstFocus = null;
            Build();
            FirstFocus?.Focus();
        }
        /// <summary>Back / cancel was pressed. Return true when handled.</summary>
        public virtual bool OnBack() => false;
        /// <summary>
        /// True for screens whose layout is chosen in <see cref="Build"/> from the orientation and which can be
        /// rebuilt at any time: <see cref="UiRoot"/> refreshes them when the display turns. (Menu screens watch
        /// the orientation themselves; the HUD adapts through style classes.)
        /// </summary>
        public virtual bool RebuildsOnOrientationChange => false;

        // ---- element helpers -------------------------------------------------------------------------------------------
        protected static VisualElement El(string classes = null, params VisualElement[] children) => UiKit.El(classes, children);
        protected static Label Text(string text, string classes = "czf-text") => UiKit.Text(text, classes);
        protected Button Btn(string text, Action onClick, string classes = null) => UiKit.Button(Ui, text, onClick, classes);

        /// <summary>The standard screen frame: a title, a scrolling body and a footer row for buttons.</summary>
        protected VisualElement Frame(string title, out VisualElement body, out VisualElement footer, bool scroll = true)
        {
            if (!string.IsNullOrEmpty(title)) Root.Add(Text(title, "czf-heading"));
            if (scroll)
            {
                ScrollView sv = new ScrollView(ScrollViewMode.Vertical);
                sv.AddToClassList("czf-scroll");
                Root.Add(sv);
                body = sv.contentContainer;
            }
            else
            {
                body = El("czf-grow");
                Root.Add(body);
            }
            footer = El("czf-row--wrap");
            Root.Add(footer);
            return body;
        }

        protected Button BackButton(VisualElement parent, string label = "Back")
        {
            Button b = Btn(label, () => Ui.Back(), "czf-button--ghost");
            parent.Add(b);
            return b;
        }
    }

    /// <summary>Shown when a screen name has no registered implementation, so a missing screen is obvious rather than a blank view.</summary>
    public sealed class MissingScreen : UiScreen
    {
        public override void Build()
        {
            Root.AddToClassList("czf-screen--solid");
            Root.Add(Text("Screen not available", "czf-heading"));
            Root.Add(Text("The screen \"" + Name + "\" has not been built yet.", "czf-text czf-centre"));
            Button b = Btn("Back to the main menu", () => App.GoToMenu("main"), "czf-button--primary");
            Root.Add(b);
            FirstFocus = b;
        }
        public override bool OnBack() { App.GoToMenu("main"); return true; }
    }

    /// <summary>Small factory helpers shared by all screens.</summary>
    public static class UiKit
    {
        public static VisualElement El(string classes = null, params VisualElement[] children)
        {
            VisualElement e = new VisualElement();
            AddClasses(e, classes);
            for (int i = 0; i < children.Length; i++) if (children[i] != null) e.Add(children[i]);
            return e;
        }

        public static void AddClasses(VisualElement e, string classes)
        {
            if (string.IsNullOrEmpty(classes)) return;
            if (classes.IndexOf(' ') < 0) { e.AddToClassList(classes); return; }
            string[] parts = classes.Split(' ');
            for (int i = 0; i < parts.Length; i++) if (parts[i].Length > 0) e.AddToClassList(parts[i]);
        }

        public static Label Text(string text, string classes = "czf-text")
        {
            Label l = new Label(text ?? "");
            AddClasses(l, classes);
            l.pickingMode = PickingMode.Ignore;
            return l;
        }

        public static Button Button(UiRoot ui, string text, Action onClick, string classes = null)
        {
            Button b = new Button { text = text ?? "" };
            b.AddToClassList("czf-button");
            AddClasses(b, classes);
            Wire(ui, b, onClick);
            return b;
        }

        /// <summary>Gives any focusable element button behaviour with the standard UI sounds.</summary>
        public static void Wire(UiRoot ui, VisualElement e, Action onClick)
        {
            e.focusable = true;
            e.RegisterCallback<FocusInEvent>(_ => ui?.PlayUi("ui_move"));
            if (e is Button b)
            {
                b.clicked += () => { ui?.PlayUi("ui_select"); onClick?.Invoke(); };
            }
            else
            {
                e.RegisterCallback<ClickEvent>(_ => { ui?.PlayUi("ui_select"); onClick?.Invoke(); });
                e.RegisterCallback<NavigationSubmitEvent>(_ => { ui?.PlayUi("ui_select"); onClick?.Invoke(); });
            }
        }

        /// <summary>A focusable card with a title, a tag line and a body.</summary>
        public static VisualElement Card(UiRoot ui, string title, string tag, string body, Action onClick, string classes = null)
        {
            VisualElement c = new VisualElement();
            c.AddToClassList("czf-card");
            AddClasses(c, classes);
            if (!string.IsNullOrEmpty(tag)) c.Add(Text(tag, "czf-card__tag"));
            if (!string.IsNullOrEmpty(title)) c.Add(Text(title, "czf-card__title"));
            if (!string.IsNullOrEmpty(body)) c.Add(Text(body, "czf-card__body"));
            if (onClick != null) Wire(ui, c, onClick);
            return c;
        }

        public static VisualElement Bar(float fraction, string fillClass = null, string barClass = null)
        {
            VisualElement bar = new VisualElement();
            bar.AddToClassList("czf-bar");
            AddClasses(bar, barClass);
            VisualElement fill = new VisualElement { name = "fill" };
            fill.AddToClassList("czf-bar__fill");
            AddClasses(fill, fillClass);
            fill.style.width = Length.Percent(Mathf.Clamp01(fraction) * 100f);
            bar.Add(fill);
            return bar;
        }

        public static void SetBar(VisualElement bar, float fraction)
        {
            VisualElement fill = bar.Q("fill");
            if (fill != null) fill.style.width = Length.Percent(Mathf.Clamp01(fraction) * 100f);
        }

        /// <summary>A labelled statistic bar (aircraft attributes: 0..100).</summary>
        public static VisualElement Stat(string label, int value, int max = 100)
        {
            VisualElement row = El("czf-row");
            Label l = Text(label, "czf-small");
            l.style.width = 220;
            row.Add(l);
            VisualElement bar = Bar(value / (float)max);
            bar.style.flexGrow = 1;
            row.Add(bar);
            Label v = Text(value.ToString(), "czf-small czf-right");
            v.style.width = 70;
            row.Add(v);
            return row;
        }

        /// <summary>A settings row with a toggle button ("On" / "Off").</summary>
        public static VisualElement Toggle(UiRoot ui, string label, bool value, Action<bool> changed)
        {
            VisualElement row = El("czf-setting");
            row.Add(Text(label, "czf-setting__label"));
            bool state = value;
            Button b = null;
            b = Button(ui, state ? "On" : "Off", () =>
            {
                state = !state;
                b.text = state ? "On" : "Off";
                b.EnableInClassList("czf-button--selected", state);
                ui?.PlayUi("ui_toggle");
                changed?.Invoke(state);
            }, "czf-button--small");
            b.EnableInClassList("czf-button--selected", state);
            b.style.minWidth = 170;
            row.Add(b);
            return row;
        }

        /// <summary>A settings row cycling through named options.</summary>
        public static VisualElement Choice(UiRoot ui, string label, string[] options, int index, Action<int> changed)
        {
            VisualElement row = El("czf-setting");
            row.Add(Text(label, "czf-setting__label"));
            int state = Mathf.Clamp(index, 0, options.Length - 1);
            Button b = null;
            b = Button(ui, options[state], () =>
            {
                state = (state + 1) % options.Length;
                b.text = options[state];
                changed?.Invoke(state);
            }, "czf-button--small");
            b.style.minWidth = 300;
            row.Add(b);
            return row;
        }

        /// <summary>A settings row with a slider and a percentage read-out.</summary>
        public static VisualElement SliderRow(UiRoot ui, string label, float value, float min, float max, Action<float> changed, Func<float, string> format = null)
        {
            VisualElement row = El("czf-setting");
            row.Add(Text(label, "czf-setting__label"));
            Slider s = new Slider(min, max) { value = value };
            s.AddToClassList("czf-slider");
            Label read = Text(format != null ? format(value) : Mathf.RoundToInt(value * 100f) + "%", "czf-setting__value");
            s.RegisterValueChangedCallback(e =>
            {
                read.text = format != null ? format(e.newValue) : Mathf.RoundToInt(e.newValue * 100f) + "%";
                changed?.Invoke(e.newValue);
            });
            s.RegisterCallback<FocusInEvent>(_ => ui?.PlayUi("ui_move"));
            row.Add(s);
            row.Add(read);
            return row;
        }

        public static VisualElement Chip(string text, string classes = null)
        {
            Label l = Text(text, "czf-chip");
            AddClasses(l, classes);
            return l;
        }

        public static string Number(long n) => n.ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("en-GB"));

        public static string Clock(float seconds)
        {
            int s = Mathf.Max(0, Mathf.FloorToInt(seconds));
            return (s / 60) + ":" + (s % 60).ToString("00");
        }

        public static string DifficultyName(Difficulty d)
        {
            switch (d) { case Difficulty.Easy: return "Easy"; case Difficulty.Medium: return "Medium"; case Difficulty.Hard: return "Hard"; default: return "Impossible"; }
        }

        public static string RarityClass(Rarity r)
        {
            switch (r) { case Rarity.Rare: return "czf-card--rare"; case Rarity.Epic: return "czf-card--epic"; case Rarity.Legendary: return "czf-card--legendary"; default: return "czf-card--common"; }
        }
    }
}
