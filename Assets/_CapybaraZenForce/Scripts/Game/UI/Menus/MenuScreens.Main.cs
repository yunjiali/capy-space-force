using System.Collections.Generic;
using CapybaraZenForce.Sim;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace CapybaraZenForce.Game
{
    public static partial class UiScreens
    {
        static partial void RegisterMenus(UiRoot ui)
        {
            ui.Register("title", () => new TitleScreen());
            ui.Register("main", () => new MainMenuScreen());
            ui.Register("aircraft", () => new AircraftScreen());
            ui.Register("pilot", () => new PilotScreen());
            ui.Register("hangar", () => new HangarScreen());
            ui.Register("equipment", () => new EquipmentScreen());
            ui.Register("weapons", () => new WeaponsScreen());
            ui.Register("worldmap", () => new WorldMapScreen());
            ui.Register("mission", () => new MissionBriefingScreen());
            ui.Register("difficulty", () => new DifficultyScreen());
            ui.Register("settings", () => new SettingsScreen());
            ui.Register("accessibility", () => new AccessibilityScreen());
            ui.Register("achievements", () => new AchievementsScreen());
            ui.Register("bosses", () => new BossCollectionScreen());
            ui.Register("synergies", () => new SynergyCollectionScreen());
            ui.Register("coop", () => new CoopScreen());
            ui.Register("survival", () => new SurvivalScreen());
            ui.Register("bossrush", () => new BossRushScreen());
            ui.Register("credits", () => new CreditsScreen());
        }
    }

    /// <summary>The title: the logo over the fleet. Any key, tap, click or gamepad button continues to the main menu.</summary>
    public sealed class TitleScreen : MenuScreen
    {
        private Button _start;
        private float _t;
        private bool _left, _pointerWired;

        protected override void BuildMenu()
        {
            Root.style.alignItems = Align.Center;
            Label logo = Text("CAPYBARA", "czf-title");
            logo.style.marginTop = Wide ? 10 : 90;
            Root.Add(logo);
            Root.Add(Text("Space Force", "czf-heading czf-gold"));
            Root.Add(Text("Stay Calm. Blast Everything.", "czf-subheading czf-centre"));

            VisualElement window = MenuKit.StageWindow(Ui, 0.9f, true);
            window.style.alignSelf = Align.Stretch;
            window.style.minHeight = Wide ? 0 : 420;
            Root.Add(window);

            _start = Btn("Press to start", Continue, "czf-button--primary");
            _start.style.minWidth = 420;
            Root.Add(_start);
            Label hint = Text(Application.isMobilePlatform ? "Tap anywhere to begin" : "Press any key or button, or click anywhere", "czf-small czf-centre");
            hint.style.marginBottom = Wide ? 0 : 60;
            Root.Add(hint);
            FirstFocus = _start;

            if (!_pointerWired)
            {
                _pointerWired = true;
                Root.RegisterCallback<PointerDownEvent>(_ => Continue());
            }
            Ui.Stage?.ShowFleet();
        }

        private void Continue()
        {
            if (_left || _t < 0.35f) return;      // ignore the press that brought the player here
            _left = true;
            Ui.Show("main");
        }

        public override void Tick(float dt)
        {
            base.Tick(dt);
            _t += dt;
            if (_start != null) _start.style.opacity = 0.72f + 0.28f * Mathf.Sin(_t * 3.2f);
            if (_left || _t < 0.35f) return;
            Keyboard kb = Keyboard.current;
            Gamepad pad = Gamepad.current;
            // Escape and Backspace mean "back" everywhere else, so they do not start the game.
            bool key = kb != null && kb.anyKey.wasPressedThisFrame && !kb.escapeKey.wasPressedThisFrame && !kb.backspaceKey.wasPressedThisFrame;
            bool button = pad != null && (pad.buttonSouth.wasPressedThisFrame || pad.startButton.wasPressedThisFrame);
            if (key || button) Continue();
        }

        public override bool OnBack() => true;      // nothing lies behind the title
    }

    /// <summary>The main menu: every mode, the hangar, the collections, settings and the extras, with the selected aircraft on the stage.</summary>
    public sealed class MainMenuScreen : MenuScreen
    {
        protected override void BuildMenu()
        {
            WidePadding();
            Profile p = Profile;
            AircraftDef aircraft = MenuKit.SelectedAircraft(p, 0);
            PilotDef pilot = MenuKit.SelectedPilot(p, 0);

            Header("CAPYBARA Space Force");
            VisualElement content = Split(out VisualElement window, 0.27f, 0.42f);
            MenuKit.MakeTurnable(Ui, window);
            Label flying = Text(aircraft.Name + "  ·  " + pilot.Name, "czf-small czf-centre");
            flying.style.position = Position.Absolute; flying.style.left = 0; flying.style.right = 0; flying.style.bottom = 0;
            window.Add(flying);

            VisualElement panel = El("czf-panel czf-grow");
            panel.style.flexBasis = 0;
            content.Add(panel);
            ScrollView sv = Scroll(panel);
            VisualElement list = sv.contentContainer;

            // ---- play ----
            int worlds = Content.Worlds.Count;
            VisualElement campaign = MenuKit.Tile(Ui, "Campaign", p.WorldsCleared + " of " + worlds + " worlds cleared  ·  " + p.Fragments + " of " + worlds + " Zen Orange fragments",
                () => { MenuState.Begin(GameMode.Campaign, 1); Go("worldmap"); }, IconKind.Orange, "czf-card--selected");
            list.Add(campaign);
            FirstFocus = campaign;

            VisualElement modes = Grid(list);
            float bestSurvival = 0f;
            for (int i = 0; i < p.Survival.Length; i++) bestSurvival = Mathf.Max(bestSurvival, p.Survival[i].BestTime);
            Half(modes, MenuKit.Tile(Ui, "Survival", bestSurvival > 0f ? "Best time " + UiKit.Clock(bestSurvival) : "Endless waves. How long can you stay calm?",
                () => { MenuState.Begin(GameMode.Survival, 1); Go("survival"); }, IconKind.Clock));

            WorldDef rushGate = MenuKit.RushGate(p);
            if (rushGate != null)
            {
                string reason = "Clear " + rushGate.Name + " to open Boss Rush";
                Half(modes, MenuKit.Tile(Ui, "Boss Rush", reason, () => Ui.Notify(reason + ".", true), IconKind.Lock, "czf-card--locked"));
            }
            else
            {
                IReadOnlyList<RushSetDef> sets = RushSets.All;
                int cleared = 0;
                for (int i = 0; i < sets.Count; i++) if (MenuKit.Rush(p, sets[i].Id).Cleared) cleared++;
                Half(modes, MenuKit.Tile(Ui, "Boss Rush", cleared + " of " + sets.Count + " sets cleared",
                    () => { MenuState.Begin(GameMode.BossRush, 1); Go("bossrush"); }, IconKind.Bolt));
            }
            Half(modes, MenuKit.Tile(Ui, "Co-op", "Two pilots, one screen", () => Go("coop"), IconKind.Paw));
            Half(modes, MenuKit.Tile(Ui, "Hangar", p.OwnedAircraft.Count + " of " + Content.Aircrafts.Count + " aircraft in the fleet",
                () => App.GoTo(GameApp.SceneHangar), IconKind.Shield));

            // ---- collection ----
            list.Add(Text("Collection", "czf-subheading"));
            VisualElement collection = Grid(list);
            int met = 0;
            for (int i = 0; i < Content.Bosses.Count; i++) if (MenuKit.Boss(p, Content.Bosses[i].Id).Seen) met++;
            int found, total;
            SynergyCollectionScreen.Count(p, out found, out total);
            Third(collection, MenuKit.Tile(Ui, "Achievements", p.Achievements.Count + " / " + Content.Achievements.Count, () => Go("achievements")));
            Third(collection, MenuKit.Tile(Ui, "Bosses", met + " / " + Content.Bosses.Count + " met", () => Go("bosses")));
            Third(collection, MenuKit.Tile(Ui, "Synergies", found + " / " + total + " found", () => Go("synergies")));

            // ---- options ----
            VisualElement options = Grid(list);
            bool canQuit = !Application.isMobilePlatform;
            float share = canQuit ? 33.333f : 50f;
            Fit(options, MenuKit.Tile(Ui, "Settings", null, () => Go("settings")), share, canQuit);
            Fit(options, MenuKit.Tile(Ui, "Credits", null, () => Go("credits")), share, canQuit);
            if (canQuit) Fit(options, MenuKit.Tile(Ui, "Quit", null, () => { App.Save(); Application.Quit(); }), share, true);

            list.Add(Text("Extras", "czf-subheading"));
            VisualElement extras = Grid(list);
            Half(extras, MenuKit.Tile(Ui, "Beam Laboratory", "Try every beam weapon", () => App.GoTo(GameApp.SceneBeamLab)));
            Half(extras, MenuKit.Tile(Ui, "Stress Test", "Measure performance on this device", () => App.GoTo(GameApp.SceneStress)));

            Ui.Stage?.ShowSelected(0);
        }

        private static VisualElement Grid(VisualElement parent)
        {
            VisualElement row = El("czf-row--wrap");
            row.style.justifyContent = Justify.FlexStart;
            row.style.alignItems = Align.Stretch;
            parent.Add(row);
            return row;
        }

        private static void Half(VisualElement row, VisualElement tile) => Fit(row, tile, 50f, false);
        private static void Third(VisualElement row, VisualElement tile) => Fit(row, tile, 33.333f, true);

        /// <summary>
        /// Sizes a tile as a share of its row (the card's own margins sit inside a wrapper so the shares add up
        /// exactly). Compact tiles use a smaller title so that three fit side by side on a phone.
        /// </summary>
        private static void Fit(VisualElement row, VisualElement tile, float percent, bool compact)
        {
            VisualElement cell = new VisualElement();
            cell.style.width = Length.Percent(percent);
            cell.style.flexShrink = 0;
            tile.style.minWidth = 0;
            tile.style.flexGrow = 1;
            if (compact)
            {
                Label title = tile.Q<Label>(null, "czf-card__title");
                if (title != null) title.style.fontSize = 30;
            }
            cell.Add(tile);
            row.Add(cell);
        }

        public override bool OnBack()
        {
            Go("title");
            return true;
        }
    }

    /// <summary>Credits and legal notices.</summary>
    public sealed class CreditsScreen : MenuScreen
    {
        protected override void BuildMenu()
        {
            Root.AddToClassList("czf-screen--dim");
            Root.Add(Text("Credits", "czf-heading"));
            ScrollView sv = Scroll(Root);
            VisualElement body = sv.contentContainer;
            body.style.alignItems = Align.Center;

            VisualElement game = Panel(body);
            game.Add(Text("CAPYBARA Space Force", "czf-title"));
            game.Add(Text("Stay Calm. Blast Everything.", "czf-subheading czf-centre"));
            if (!string.IsNullOrEmpty(Application.version)) game.Add(Text("Version " + Application.version, "czf-small czf-centre"));
            game.Add(Text("Made with Unity", "czf-text czf-centre"));

            VisualElement made = Panel(body);
            made.Add(Text("Original work", "czf-subheading"));
            made.Add(Text("Every model, shader, sound effect and piece of music in this game is procedurally generated original work, created for CAPYBARA Space Force. No third-party art or audio is used.", "czf-text"));

            VisualElement font = Panel(body);
            font.Add(Text("Typeface", "czf-subheading"));
            font.Add(Text("Fredoka — © 2016 The Fredoka Project Authors, SIL Open Font License 1.1", "czf-text"));

            VisualElement promise = Panel(body);
            promise.Add(Text("Our promise", "czf-subheading"));
            promise.Add(Text("No adverts, no loot boxes, no accounts and no data collection. Orange Coins and Zen Crystals are only ever earned by playing.", "czf-text"));
            promise.Add(Text("Thank you for flying with the squadron.", "czf-text czf-gold"));

            VisualElement footer = Footer();
            FirstFocus = BackButton(footer);
            Ui.Stage?.Hide();
        }

        private VisualElement Panel(VisualElement body)
        {
            VisualElement panel = El("czf-panel");
            panel.style.width = Wide ? 1000 : Length.Percent(96);
            body.Add(panel);
            return panel;
        }

        public override bool OnBack()
        {
            Go("main");
            return true;
        }
    }
}
