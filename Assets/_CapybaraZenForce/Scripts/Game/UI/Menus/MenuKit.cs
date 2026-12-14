using System;
using System.Collections.Generic;
using CapybaraZenForce.Sim;
using UnityEngine;
using UnityEngine.UIElements;

namespace CapybaraZenForce.Game
{
    /// <summary>
    /// Base class of the front-end screens. Adds what every menu needs on top of <see cref="UiScreen"/>: a rebuild
    /// when the display orientation changes, scroll positions and focus that survive a rebuild, lists that follow
    /// the gamepad / keyboard focus, scene-aware navigation and the shared header / footer / stage layout.
    /// </summary>
    public abstract class MenuScreen : UiScreen
    {
        private bool _builtLandscape, _wired;
        private float _navigatedAt = -9f;

        /// <summary>Key of the control that should receive focus after the next rebuild (see <see cref="Keyed{T}"/>).</summary>
        protected string FocusKey;
        /// <summary>The screen's main list; its scroll position is kept across <see cref="Refresh"/>.</summary>
        protected ScrollView MainScroll;
        protected bool Wide => Ui.Landscape;

        /// <summary>True while this screen is shown on top of another one (settings opened from the pause menu).</summary>
        protected bool IsOverlay => MissionRunner.Current != null || (Ui.CurrentName.Length > 0 && Ui.CurrentName != Name);

        public sealed override void Build()
        {
            _builtLandscape = Ui.Landscape;
            MainScroll = null;
            if (!_wired)
            {
                _wired = true;
                Root.RegisterCallback<NavigationMoveEvent>(_ => _navigatedAt = Time.unscaledTime, TrickleDown.TrickleDown);
                Root.RegisterCallback<FocusInEvent>(FollowFocus);
            }
            BuildMenu();
        }

        protected abstract void BuildMenu();

        public override void Tick(float dt)
        {
            if (Ui.Landscape != _builtLandscape) Refresh();
        }

        public override void Refresh()
        {
            bool had = MainScroll != null;
            Vector2 offset = had ? MainScroll.scrollOffset : Vector2.zero;
            base.Refresh();
            if (had && MainScroll != null) MenuKit.RestoreScroll(MainScroll, offset);
        }

        /// <summary>Keeps the focused control visible when focus moves with the keyboard or a gamepad.</summary>
        private void FollowFocus(FocusInEvent e)
        {
            if (Time.unscaledTime - _navigatedAt > 0.25f) return;
            VisualElement target = e.target as VisualElement;
            if (target == null) return;
            for (VisualElement p = target.parent; p != null && p != Root; p = p.parent)
            {
                if (!(p is ScrollView sv)) continue;
                if (sv.contentContainer.Contains(target)) sv.ScrollTo(target);
                break;
            }
        }

        // ---- navigation ------------------------------------------------------------------------------------------------
        /// <summary>Opens another front-end screen, changing scene when the target does not live in the current one.</summary>
        protected void Go(string target) => MenuKit.Go(this, target);

        /// <summary>Marks a control so that it regains focus after a rebuild caused by its own action.</summary>
        protected T Keyed<T>(T control, string key) where T : Focusable
        {
            if (key != null && key == FocusKey) FirstFocus = control;
            return control;
        }

        /// <summary>Something was bought or selected: save, rebuild and put the focus back where it was.</summary>
        protected void Changed(string focusKey)
        {
            FocusKey = focusKey;
            App.Save();
            Refresh();
        }

        // ---- layout ----------------------------------------------------------------------------------------------------
        /// <summary>Uses nearly the full width in landscape (screens that share the display with the 3D stage).</summary>
        protected void WidePadding()
        {
            if (Wide) { Root.style.paddingLeft = 44; Root.style.paddingRight = 44; }
            else { Root.style.paddingLeft = StyleKeyword.Null; Root.style.paddingRight = StyleKeyword.Null; }
        }

        /// <summary>Title on the left, the two currency balances on the right, and an optional line of context below.</summary>
        protected VisualElement Header(string title, bool currency = true, string note = null)
        {
            VisualElement row = El("czf-row--spread");
            Label t = Text(title, "czf-heading");
            t.style.unityTextAlign = TextAnchor.MiddleLeft;
            t.style.flexShrink = 1; t.style.marginBottom = 4;
            row.Add(t);
            if (currency) row.Add(MenuKit.Currency(Profile));
            Root.Add(row);
            if (!string.IsNullOrEmpty(note))
            {
                Label n = Text(note, "czf-small");
                n.style.marginBottom = 8;
                Root.Add(n);
            }
            return row;
        }

        protected ScrollView Scroll(VisualElement parent)
        {
            ScrollView sv = new ScrollView(ScrollViewMode.Vertical);
            sv.AddToClassList("czf-scroll");
            sv.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            parent.Add(sv);
            if (MainScroll == null) MainScroll = sv;
            return sv;
        }

        protected VisualElement Footer()
        {
            VisualElement footer = El("czf-row--wrap");
            footer.style.flexShrink = 0;
            Root.Add(footer);
            return footer;
        }

        /// <summary>A titled panel inside a list.</summary>
        protected VisualElement Section(VisualElement parent, string title, string classes = "czf-panel")
        {
            VisualElement panel = El(classes);
            if (!string.IsNullOrEmpty(title)) panel.Add(Text(title, "czf-subheading"));
            parent.Add(panel);
            return panel;
        }

        /// <summary>
        /// Splits the screen into the transparent stage window and a content column: the window sits above the
        /// content in portrait and to its left in landscape. The stage subject follows the window automatically.
        /// </summary>
        protected VisualElement Split(out VisualElement window, float portraitShare = 0.3f, float landscapeShare = 0.42f, float fill = 0.8f)
        {
            VisualElement body = El(Wide ? "czf-row czf-grow" : "czf-col czf-grow");
            body.style.alignItems = Align.Stretch;
            Root.Add(body);
            window = MenuKit.StageWindow(Ui, fill);
            window.style.flexGrow = 0; window.style.flexShrink = 0;
            window.style.flexBasis = Length.Percent((Wide ? landscapeShare : portraitShare) * 100f);
            window.style.minHeight = Wide ? 0 : 300;
            VisualElement content = El("czf-col");
            content.style.flexGrow = 1; content.style.flexBasis = 0;
            body.Add(window); body.Add(content);
            return content;
        }
    }

    /// <summary>Helpers shared by the front-end screens: currency, costs, locks, purchase messages, records and the stage window.</summary>
    public static class MenuKit
    {
        // ---- navigation ------------------------------------------------------------------------------------------------
        public static bool IsHangarScreen(string name) =>
            name == "hangar" || name == "aircraft" || name == "pilot" || name == "equipment" || name == "weapons";

        /// <summary>
        /// Shows a front-end screen. Inside the menu scene every screen is shown directly; inside the Hangar scene only
        /// the hangar screens are, and everything else goes back through the menu scene.
        /// </summary>
        public static void Go(UiScreen from, string target)
        {
            GameApp app = from.App;
            if (app.CurrentMode == EntryMode.Menu || (app.CurrentMode == EntryMode.Hangar && IsHangarScreen(target))) from.Ui.Show(target);
            else app.GoToMenu(target);
        }

        // ---- small elements --------------------------------------------------------------------------------------------
        public static VisualElement IconLine(IconKind icon, string text, string classes = "czf-small", float size = 34f, Color? colour = null)
        {
            VisualElement row = UiKit.El("czf-row");
            row.pickingMode = PickingMode.Ignore;
            UiIcon i = new UiIcon(icon, size, colour);
            i.style.marginRight = 10;
            row.Add(i);
            Label l = UiKit.Text(text, classes);
            l.style.flexShrink = 1;
            row.Add(l);
            return row;
        }

        public static VisualElement LockLine(string reason) => IconLine(IconKind.Lock, reason, "czf-small czf-muted");

        /// <summary>"Label: value" on one line, the value in the accent colour.</summary>
        public static VisualElement Fact(string label, string value, string valueClasses = "czf-text czf-gold")
        {
            VisualElement row = UiKit.El("czf-row--spread");
            row.pickingMode = PickingMode.Ignore;
            Label l = UiKit.Text(label, "czf-small");
            l.style.marginRight = 16;
            row.Add(l);
            Label v = UiKit.Text(value, valueClasses + " czf-right");
            v.style.flexShrink = 1;
            row.Add(v);
            return row;
        }

        /// <summary>The player's Orange Coins and Zen Crystals.</summary>
        public static VisualElement Currency(Profile p)
        {
            VisualElement row = UiKit.El("czf-row");
            row.pickingMode = PickingMode.Ignore;
            row.style.flexShrink = 0;
            row.Add(new UiIcon(IconKind.Coin, 44f));
            Label coins = UiKit.Text(UiKit.Number(p.Coins), "czf-subheading czf-gold");
            coins.style.marginLeft = 8; coins.style.marginRight = 22;
            row.Add(coins);
            row.Add(new UiIcon(IconKind.Crystal, 44f));
            Label crystals = UiKit.Text(UiKit.Number(p.Crystals), "czf-subheading czf-cyan");
            crystals.style.marginLeft = 8;
            row.Add(crystals);
            return row;
        }

        /// <summary>A price (or reward) in coins and / or crystals; "Free" when both are zero.</summary>
        public static VisualElement Cost(long coins, int crystals, string free = "Free", float size = 34f)
        {
            VisualElement row = UiKit.El("czf-row");
            row.pickingMode = PickingMode.Ignore;
            row.style.flexShrink = 0;
            if (coins <= 0 && crystals <= 0) { row.Add(UiKit.Text(free, "czf-small")); return row; }
            if (coins > 0)
            {
                row.Add(new UiIcon(IconKind.Coin, size));
                Label l = UiKit.Text(UiKit.Number(coins), "czf-text czf-gold");
                l.style.marginLeft = 6; l.style.marginRight = 16;
                row.Add(l);
            }
            if (crystals > 0)
            {
                row.Add(new UiIcon(IconKind.Crystal, size));
                Label l = UiKit.Text(UiKit.Number(crystals), "czf-text czf-cyan");
                l.style.marginLeft = 6; l.style.marginRight = 16;
                row.Add(l);
            }
            return row;
        }

        public static VisualElement Stars(int stars, int of = 3, float size = 36f)
        {
            VisualElement row = UiKit.El("czf-row");
            row.pickingMode = PickingMode.Ignore;
            for (int i = 0; i < of; i++) row.Add(new UiIcon(i < stars ? IconKind.Star : IconKind.StarEmpty, size));
            return row;
        }

        public static VisualElement Hearts(int hearts, float size = 34f)
        {
            VisualElement row = UiKit.El("czf-row");
            row.pickingMode = PickingMode.Ignore;
            row.style.flexWrap = Wrap.Wrap;
            for (int i = 0; i < hearts; i++) row.Add(new UiIcon(IconKind.Heart, size));
            return row;
        }

        /// <summary>A focusable menu entry with an optional icon and a line of detail under its title.</summary>
        public static VisualElement Tile(UiRoot ui, string title, string detail, Action onClick, IconKind? icon = null, string classes = null)
        {
            VisualElement c = new VisualElement();
            c.AddToClassList("czf-card");
            UiKit.AddClasses(c, classes);
            c.style.minHeight = 104;
            c.style.justifyContent = Justify.Center;
            VisualElement row = UiKit.El("czf-row");
            row.pickingMode = PickingMode.Ignore;
            if (icon.HasValue)
            {
                UiIcon i = new UiIcon(icon.Value, 40f);
                i.style.marginRight = 12;
                row.Add(i);
            }
            Label t = UiKit.Text(title, "czf-card__title");
            t.style.flexShrink = 1;
            row.Add(t);
            c.Add(row);
            if (!string.IsNullOrEmpty(detail)) c.Add(UiKit.Text(detail, "czf-card__body"));
            if (onClick != null) UiKit.Wire(ui, c, onClick);
            return c;
        }

        /// <summary>A small square of colour (paint scheme previews).</summary>
        public static VisualElement Swatch(uint rgb, float size = 40f)
        {
            VisualElement e = new VisualElement();
            e.pickingMode = PickingMode.Ignore;
            e.style.width = size; e.style.height = size; e.style.marginRight = 8;
            e.style.borderTopLeftRadius = 10; e.style.borderTopRightRadius = 10; e.style.borderBottomLeftRadius = 10; e.style.borderBottomRightRadius = 10;
            e.style.backgroundColor = Rgb(rgb);
            Color edge = new Color(1f, 1f, 1f, 0.35f);
            e.style.borderLeftWidth = 2; e.style.borderRightWidth = 2; e.style.borderTopWidth = 2; e.style.borderBottomWidth = 2;
            e.style.borderLeftColor = edge; e.style.borderRightColor = edge; e.style.borderTopColor = edge; e.style.borderBottomColor = edge;
            return e;
        }

        public static Color Rgb(uint rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

        // ---- text ------------------------------------------------------------------------------------------------------
        private static readonly Element[] ElementOrder =
        {
            Element.Zen, Element.Fire, Element.Frost, Element.Lightning, Element.Gravity, Element.Bubble, Element.Nature, Element.Solar,
            Element.Prism, Element.Blast, Element.Star, Element.Missile, Element.Drone, Element.Blade, Element.Shield
        };
        private static readonly string[] ElementLabels =
        {
            "Zen", "Fire", "Frost", "Lightning", "Gravity", "Water", "Nature", "Solar",
            "Prism", "Blast", "Star", "Missile", "Drone", "Blade", "Shield"
        };

        /// <summary>The names of the elements in a set ("Fire", "Star or Blast" …); empty for none.</summary>
        public static string ElementNames(Element set, string joiner = ", ")
        {
            string s = "";
            for (int i = 0; i < ElementOrder.Length; i++)
            {
                if ((set & ElementOrder[i]) == 0) continue;
                s = s.Length == 0 ? ElementLabels[i] : s + joiner + ElementLabels[i];
            }
            return s;
        }

        /// <summary>"+20 %" for a bonus of 0.2 (the spacing the content tables use).</summary>
        public static string Percent(float fraction) => (fraction >= 0f ? "+" : "-") + Mathf.RoundToInt(Mathf.Abs(fraction) * 100f) + " %";

        /// <summary>"×1.35" style multiplier without trailing zeros.</summary>
        public static string Times(float multiplier) => "×" + multiplier.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);

        public static string TimeOrDash(float seconds) => seconds > 0f ? UiKit.Clock(seconds) : "—";

        public static string PlayerName(int slot) => "Player " + (slot + 1);

        // ---- profile readers that never create records -----------------------------------------------------------------
        private static readonly WorldRecord NoWorld = new WorldRecord();
        private static readonly BossRecord NoBoss = new BossRecord();
        private static readonly RushRecord NoRush = new RushRecord();

        public static WorldRecord World(Profile p, string id) => id != null && p.Worlds.TryGetValue(id, out WorldRecord r) ? r : NoWorld;
        public static BossRecord Boss(Profile p, string id) => id != null && p.Bosses.TryGetValue(id, out BossRecord r) ? r : NoBoss;
        public static RushRecord Rush(Profile p, string id) => id != null && p.Rush.TryGetValue(id, out RushRecord r) ? r : NoRush;

        /// <summary>A boss's name once it has been met, otherwise "???".</summary>
        public static string BossName(Profile p, string bossId)
        {
            BossDef b = Content.Boss(bossId);
            return b != null && Boss(p, bossId).Seen ? b.Name : "???";
        }

        /// <summary>The aircraft a slot will fly (the same fallback the simulation uses when the selection is not owned).</summary>
        public static AircraftDef SelectedAircraft(Profile p, int slot)
        {
            slot = Mathf.Clamp(slot, 0, 1);
            AircraftDef a = p.OwnedAircraft.Contains(p.SelectedAircraft[slot]) ? Content.Aircraft(p.SelectedAircraft[slot]) : null;
            return a ?? Content.Aircraft(Profile.StarterAircraft) ?? Content.Aircrafts[0];
        }

        public static PilotDef SelectedPilot(Profile p, int slot)
        {
            slot = Mathf.Clamp(slot, 0, 1);
            PilotDef d = p.OwnedPilots.Contains(p.SelectedPilot[slot]) ? Content.Pilot(p.SelectedPilot[slot]) : null;
            return d ?? Content.Pilot(Profile.StarterPilot) ?? Content.Pilots[0];
        }

        public static SkinDef SelectedSkin(Profile p, AircraftDef a) =>
            a != null && p.SelectedSkin.TryGetValue(a.Id, out string id) ? Content.Skin(id) : null;

        /// <summary>The first world a Boss Rush set still needs, i.e. the earliest way into the mode (null when a set is open).</summary>
        public static WorldDef RushGate(Profile p)
        {
            WorldDef gate = null;
            IReadOnlyList<RushSetDef> all = RushSets.All;
            for (int i = 0; i < all.Count; i++)
            {
                if (RushSets.Unlocked(p, all[i])) return null;
                WorldDef w = Content.World(all[i].RequiresWorldId);
                if (w != null && (gate == null || w.Index < gate.Index)) gate = w;
            }
            return gate;
        }

        // ---- purchases -------------------------------------------------------------------------------------------------
        /// <summary>
        /// Tells the player how a purchase went. Returns true when it succeeded. The costs are only used to say how
        /// much is still missing.
        /// </summary>
        public static bool Report(UiRoot ui, Profile p, PurchaseResult result, string bought, string locked, long costCoins = 0, int costCrystals = 0)
        {
            switch (result)
            {
                case PurchaseResult.Ok:
                    ui.Notify(bought);
                    return true;
                case PurchaseResult.AlreadyOwned:
                    ui.Notify("You already own this.");
                    return false;
                case PurchaseResult.NotEnoughCoins:
                {
                    long missing = costCoins - p.Coins;
                    ui.Notify(missing > 0 ? "You need " + UiKit.Number(missing) + " more Orange Coins. Every mission earns some!"
                                          : "Not enough Orange Coins yet. Every mission earns some!", true);
                    return false;
                }
                case PurchaseResult.NotEnoughCrystals:
                {
                    int missing = costCrystals - p.Crystals;
                    ui.Notify(missing > 0 ? "You need " + UiKit.Number(missing) + " more Zen Crystals. Achievements, Survival and Boss Rush award them."
                                          : "Not enough Zen Crystals yet. Achievements, Survival and Boss Rush award them.", true);
                    return false;
                }
                case PurchaseResult.Locked:
                    ui.Notify(string.IsNullOrEmpty(locked) ? "This is still locked." : locked, true);
                    return false;
                case PurchaseResult.MaxLevel:
                    ui.Notify("Already at the highest level.");
                    return false;
                default:
                    ui.Notify("That item could not be found.", true);
                    return false;
            }
        }

        // ---- challenge modifiers ---------------------------------------------------------------------------------------
        /// <summary>The optional challenge modifiers as a list of switches. <paramref name="changed"/> runs after every switch.</summary>
        public static void ModifierList(UiRoot ui, VisualElement parent, List<string> active, Action changed)
        {
            for (int i = 0; i < Content.Modifiers.Count; i++)
            {
                ModifierDef m = Content.Modifiers[i];
                string label = m.RewardBonus != 0f ? m.Name + "  ·  " + Percent(m.RewardBonus) + " rewards" : m.Name;
                parent.Add(UiKit.Toggle(ui, label, active.Contains(m.Id), on =>
                {
                    MenuState.SetModifier(active, m.Id, on);
                    changed?.Invoke();
                }));
                Label d = UiKit.Text(m.Description, "czf-small");
                d.style.marginLeft = 8; d.style.marginBottom = 6;
                parent.Add(d);
            }
        }

        /// <summary>"Rewards ×1.35" for the active modifiers (the multiplier the simulation will apply).</summary>
        public static string ModifierSummary(List<string> active)
        {
            string[] ids = MenuState.Ordered(active);
            if (ids.Length == 0) return "No modifiers: standard rules and standard rewards.";
            return ids.Length + (ids.Length == 1 ? " modifier active" : " modifiers active") + "  ·  rewards " + Times(RunRules.From(ids).RewardMul);
        }

        // ---- scrolling -------------------------------------------------------------------------------------------------
        /// <summary>Puts a rebuilt list back where it was once its layout is known.</summary>
        public static void RestoreScroll(ScrollView sv, Vector2 offset)
        {
            if (sv == null || offset == Vector2.zero) return;
            EventCallback<GeometryChangedEvent> once = null;
            once = _ =>
            {
                sv.contentContainer.UnregisterCallback(once);
                sv.scrollOffset = offset;
            };
            sv.contentContainer.RegisterCallback(once);
        }

        /// <summary>Scrolls a freshly built list to one of its items once its layout is known.</summary>
        public static void KeepInView(ScrollView sv, VisualElement item)
        {
            if (sv == null || item == null) return;
            EventCallback<GeometryChangedEvent> once = null;
            once = _ =>
            {
                sv.contentContainer.UnregisterCallback(once);
                if (sv.contentContainer.Contains(item)) sv.ScrollTo(item);
            };
            sv.contentContainer.RegisterCallback(once);
        }

        // ---- the 3D stage ----------------------------------------------------------------------------------------------
        /// <summary>
        /// Reserves a transparent area of the screen for the 3D stage and keeps the stage subject centred in it,
        /// whatever the orientation or layout: whenever the area is laid out, the subject is placed at its centre
        /// and sized to <paramref name="fill"/> of its shorter side. <paramref name="fleet"/> frames the title
        /// screen's formation (a leader with two wingmen behind) instead of a single subject.
        /// </summary>
        public static VisualElement StageWindow(UiRoot ui, float fill = 0.8f, bool fleet = false)
        {
            VisualElement window = new VisualElement { name = "stage-window" };
            window.AddToClassList("czf-stage-window");
            window.pickingMode = PickingMode.Ignore;
            bool snap = ui.Stage == null || ui.Stage.Showing == MenuStage.Subject.None;
            window.RegisterCallback<GeometryChangedEvent>(_ =>
            {
                PlaceStage(ui, window, fill, fleet, snap);
                snap = false;
            });
            return window;
        }

        private static void PlaceStage(UiRoot ui, VisualElement window, float fill, bool fleet, bool snap)
        {
            MenuStage stage = ui.Stage;
            if (stage == null || ui.Root == null) return;
            Rect all = ui.Root.worldBound, r = window.worldBound;
            if (float.IsNaN(r.width) || float.IsNaN(r.height) || r.width < 2f || r.height < 2f || all.width < 2f || all.height < 2f) return;
            float shorter = Mathf.Min(all.width, all.height);
            float cx = r.center.x, cy = r.center.y, radius;
            if (fleet)
            {
                // The formation is about 5.2 radii wide and 3.6 tall, with the leader 0.6 of a radius above its middle.
                radius = fill * Mathf.Min(r.width / 5.2f, r.height / 3.6f);
                cy -= radius * 0.6f;
            }
            else radius = fill * 0.5f * Mathf.Min(r.width, r.height);
            stage.Place((cx - all.xMin) / all.width, 1f - (cy - all.yMin) / all.height, radius / (shorter * 0.5f), snap);
        }

        /// <summary>Lets the player turn the stage subject by dragging across the stage window.</summary>
        public static void MakeTurnable(UiRoot ui, VisualElement window)
        {
            window.pickingMode = PickingMode.Position;
            bool dragging = false;
            float lastX = 0f;
            window.RegisterCallback<PointerDownEvent>(e =>
            {
                if (ui.Stage == null) return;
                dragging = true; lastX = e.position.x;
                ui.Stage.HoldTurn = true;
                window.CapturePointer(e.pointerId);
            });
            window.RegisterCallback<PointerMoveEvent>(e =>
            {
                if (!dragging || ui.Stage == null) return;
                ui.Stage.Turn = Mathf.Clamp(ui.Stage.Turn + (e.position.x - lastX) * 0.012f, -Mathf.PI, Mathf.PI);
                lastX = e.position.x;
            });
            window.RegisterCallback<PointerUpEvent>(e =>
            {
                if (!dragging) return;
                dragging = false;
                if (window.HasPointerCapture(e.pointerId)) window.ReleasePointer(e.pointerId);
                if (ui.Stage != null) ui.Stage.HoldTurn = false;
            });
            window.RegisterCallback<PointerCaptureOutEvent>(_ =>
            {
                dragging = false;
                if (ui.Stage != null) ui.Stage.HoldTurn = false;
            });
            window.RegisterCallback<DetachFromPanelEvent>(_ =>
            {
                if (dragging && ui.Stage != null) ui.Stage.HoldTurn = false;
                dragging = false;
            });
        }
    }
}
