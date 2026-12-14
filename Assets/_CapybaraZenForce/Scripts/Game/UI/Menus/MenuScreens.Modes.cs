using System.Collections.Generic;
using CapybaraZenForce.Sim;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace CapybaraZenForce.Game
{
    /// <summary>Local two-player set-up: each pilot's aircraft, pilot and controls, how co-op works, and the mode to play.</summary>
    public sealed class CoopScreen : MenuScreen
    {
        private int _pads = -1, _shown;
        private float _poll;

        protected override void BuildMenu()
        {
            Profile p = Profile;
            App.Input?.AssignDevices(InputHub.MaxPlayers);        // so that each slot knows which device it would use
            _pads = Gamepad.all.Count;

            WidePadding();
            Header("Co-op", false, "Two pilots, one screen, one adventure.");
            VisualElement content = Split(out VisualElement window, 0.22f, 0.36f);
            MenuKit.MakeTurnable(Ui, window);
            ScrollView sv = Scroll(content);
            VisualElement body = sv.contentContainer;

            VisualElement players = El(Wide ? "czf-row" : "czf-col");
            players.style.alignItems = Align.Stretch;
            body.Add(players);
            for (int slot = 0; slot < InputHub.MaxPlayers; slot++) players.Add(PlayerPanel(p, slot));

            VisualElement how = Section(body, "How co-op works", "czf-panel czf-panel--soft");
            how.Add(MenuKit.IconLine(IconKind.Paw, "You share one screen. Each pilot has their own hearts, shields and upgrades; coins and progress are shared."));
            how.Add(MenuKit.IconLine(IconKind.Heart, "If your partner is shot down, fly right next to them for a moment to bring them back."));
            how.Add(MenuKit.IconLine(IconKind.Shield, "Fly close together to share a bubble shield."));
            how.Add(MenuKit.IconLine(IconKind.Bolt, "Spread out while you both fire and a cross-beam of light joins your aircraft, burning whatever flies between you. A lightning pilot turns it into a lightning network."));
            how.Add(MenuKit.IconLine(IconKind.Orange, "Enter Zen Mode together and your two ultimates merge into one enormous Zen Nova."));
            how.Add(MenuKit.IconLine(IconKind.Star, "Each pilot has their own help options, such as auto-fire and aim assist, under Settings."));
            how.Add(MenuKit.IconLine(IconKind.Clock, "Player 1 can also steer by dragging on the screen."));

            body.Add(Text("Choose a mode", "czf-subheading"));
            VisualElement modes = El(Wide ? "czf-row" : "czf-col");
            modes.style.alignItems = Align.Stretch;
            body.Add(modes);
            VisualElement campaign = Mode(modes, MenuKit.Tile(Ui, "Campaign", "Fly the story together", () => { MenuState.Begin(GameMode.Campaign, 2); Go("worldmap"); }, IconKind.Orange, "czf-card--selected"));
            Mode(modes, MenuKit.Tile(Ui, "Survival", "Endless waves for two", () => { MenuState.Begin(GameMode.Survival, 2); Go("survival"); }, IconKind.Clock));
            WorldDef gate = MenuKit.RushGate(p);
            if (gate != null)
            {
                string reason = "Clear " + gate.Name + " to open Boss Rush";
                Mode(modes, MenuKit.Tile(Ui, "Boss Rush", reason, () => Ui.Notify(reason + ".", true), IconKind.Lock, "czf-card--locked"));
            }
            else Mode(modes, MenuKit.Tile(Ui, "Boss Rush", "Boss after boss, side by side", () => { MenuState.Begin(GameMode.BossRush, 2); Go("bossrush"); }, IconKind.Bolt));

            VisualElement footer = Footer();
            BackButton(footer);
            FirstFocus ??= campaign;
            Present(_shown);
        }

        private static VisualElement Mode(VisualElement row, VisualElement tile)
        {
            tile.style.minWidth = 0; tile.style.flexGrow = 1; tile.style.flexBasis = 0;
            row.Add(tile);
            return tile;
        }

        private VisualElement PlayerPanel(Profile p, int slot)
        {
            AircraftDef a = MenuKit.SelectedAircraft(p, slot);
            PilotDef pilot = MenuKit.SelectedPilot(p, slot);
            VisualElement panel = El("czf-panel");
            panel.style.flexGrow = 1; panel.style.flexBasis = 0;
            panel.Add(Text(MenuKit.PlayerName(slot), "czf-subheading"));
            string device = App.Input != null ? App.Input.Slots[slot].DeviceLabel : "";
            panel.Add(string.IsNullOrEmpty(device)
                ? MenuKit.IconLine(IconKind.Lock, slot == 0 ? "No keyboard or gamepad found. Touch still works for Player 1." : "No keyboard or gamepad found yet. Connect a gamepad for Player 2.", "czf-small czf-red")
                : MenuKit.IconLine(IconKind.Bolt, "Plays with: " + device, "czf-small czf-cyan"));
            panel.Add(MenuKit.Fact("Aircraft", a.Name));
            panel.Add(MenuKit.Fact("Pilot", pilot.Name));
            VisualElement buttons = El("czf-row--wrap");
            buttons.style.justifyContent = Justify.FlexStart;
            buttons.Add(Keyed(Btn("Change aircraft", () => Loadout(slot, "aircraft")), "aircraft:" + slot));
            buttons.Add(Keyed(Btn("Change pilot", () => Loadout(slot, "pilot")), "pilot:" + slot));
            panel.Add(buttons);
            // Looking at a player's panel shows that player's aircraft on the stage.
            panel.RegisterCallback<FocusInEvent>(_ => Present(slot));
            panel.RegisterCallback<PointerEnterEvent>(_ => Present(slot));
            return panel;
        }

        private void Loadout(int slot, string screen)
        {
            MenuState.PickSlot = slot;
            MenuState.PickReturn = "coop";
            FocusKey = screen + ":" + slot;
            Go(screen);
        }

        private void Present(int slot)
        {
            _shown = Mathf.Clamp(slot, 0, InputHub.MaxPlayers - 1);
            Ui.Stage?.ShowSelected(_shown);
        }

        public override void Tick(float dt)
        {
            base.Tick(dt);
            _poll -= dt;
            if (_poll > 0f) return;
            _poll = 1f;
            if (Gamepad.all.Count != _pads) Refresh();      // a gamepad was connected or removed: show who plays with what
        }

        public override void OnHide()
        {
            // The menus are a one-player space again; a mission assigns devices for its own player count when it starts.
            if (MissionRunner.Current == null) App.Input?.AssignDevices(1);
        }

        public override bool OnBack()
        {
            Go("main");
            return true;
        }
    }

    /// <summary>Survival set-up: the environment, optional challenge modifiers and the personal bests.</summary>
    public sealed class SurvivalScreen : MenuScreen
    {
        private readonly List<VisualElement> _cards = new List<VisualElement>(12);
        private readonly List<string> _cardWorlds = new List<string>(12);
        private Label _summary;

        protected override void BuildMenu()
        {
            Root.AddToClassList("czf-screen--dim");
            Profile p = Profile;
            MenuState.Mode = GameMode.Survival;
            _cards.Clear(); _cardWorlds.Clear();

            Header("Survival", false, MenuState.Coop ? "Endless waves  ·  Two players" : "Endless waves");
            ScrollView sv = Scroll(Root);
            VisualElement list = sv.contentContainer;
            list.Add(Text("Enemies from every world arrive in waves that grow fiercer, with a boss at the end of each. After every boss there is a short breather: pause there to bank your rewards and finish, or fly on for more.", "czf-text"));

            // ---- environment ----
            list.Add(Text("Environment", "czf-subheading"));
            list.Add(Text("The scenery you fly over. Worlds you have opened in the campaign appear here.", "czf-small"));
            VisualElement worlds = El("czf-row--wrap");
            worlds.style.justifyContent = Justify.FlexStart;
            worlds.style.alignItems = Align.Stretch;
            list.Add(worlds);
            WorldDef chosen = MenuState.SurvivalWorld(p);
            int closed = 0;
            for (int i = 0; i < Content.Worlds.Count; i++)
            {
                WorldDef w = Content.Worlds[i];
                if (!p.WorldUnlocked(w)) { closed++; continue; }
                VisualElement card = UiKit.Card(Ui, w.Name, "World " + (w.Index + 1), w.Subtitle, () => Choose(w));
                card.style.width = Wide ? Length.Percent(31) : Length.Percent(47);
                card.style.minWidth = 0;
                _cards.Add(card); _cardWorlds.Add(w.Id);
                worlds.Add(card);
                if (w == chosen) FirstFocus ??= card;
            }
            if (closed > 0) list.Add(MenuKit.LockLine(closed == 1 ? "One more environment opens as you clear the campaign." : closed + " more environments open as you clear the campaign."));
            Mark(chosen.Id);

            // ---- modifiers ----
            VisualElement mods = Section(list, "Challenge modifiers", "czf-panel czf-panel--soft");
            mods.Add(Text("Entirely optional. Each one makes the run harder and the rewards bigger.", "czf-small"));
            MenuKit.ModifierList(Ui, mods, MenuState.SurvivalModifiers, UpdateSummary);
            _summary = Text("", "czf-text czf-gold");
            mods.Add(_summary);
            UpdateSummary();

            // ---- records ----
            VisualElement records = Section(list, "Personal bests", "czf-panel czf-panel--soft");
            bool any = false;
            for (int d = 0; d < Content.Difficulties.Count && d < p.Survival.Length; d++)
            {
                SurvivalRecord r = p.Survival[d];
                VisualElement row = El("czf-setting");
                row.Add(Text(Content.Difficulties[d].Name, "czf-setting__label"));
                if (r.BestTime > 0f || r.BestScore > 0)
                {
                    any = true;
                    VisualElement right = El("czf-row");
                    right.style.flexWrap = Wrap.Wrap; right.style.justifyContent = Justify.FlexEnd;
                    right.Add(new UiIcon(IconKind.Clock, 30f));
                    Label time = Text(UiKit.Clock(r.BestTime), "czf-small czf-gold");
                    time.style.marginLeft = 6; time.style.marginRight = 16;
                    right.Add(time);
                    Label score = Text(UiKit.Number(r.BestScore) + " points", "czf-small");
                    score.style.marginRight = 16;
                    right.Add(score);
                    right.Add(Text(r.BestSegments == 1 ? "1 wave cleared" : r.BestSegments + " waves cleared", "czf-small"));
                    row.Add(right);
                }
                else row.Add(Text("No run yet", "czf-small czf-muted"));
                records.Add(row);
            }
            if (!any) records.Add(Text("Your first run will set the bar. No pressure!", "czf-small"));

            VisualElement footer = Footer();
            BackButton(footer);
            Button go = Btn("Choose difficulty", () => Go("difficulty"), "czf-button--primary");
            footer.Add(go);
            FirstFocus ??= go;
            Ui.Stage?.Hide();
        }

        private void Choose(WorldDef w)
        {
            if (!Profile.WorldUnlocked(w)) { Ui.Notify(w.Name + " is not open yet.", true); return; }
            MenuState.SurvivalWorldId = w.Id;
            Mark(w.Id);
        }

        private void Mark(string worldId)
        {
            for (int i = 0; i < _cards.Count; i++) _cards[i].EnableInClassList("czf-card--selected", _cardWorlds[i] == worldId);
        }

        private void UpdateSummary()
        {
            if (_summary != null) _summary.text = MenuKit.ModifierSummary(MenuState.SurvivalModifiers);
        }

        public override bool OnBack()
        {
            Go(MenuState.Coop ? "coop" : "main");
            return true;
        }
    }

    /// <summary>Boss Rush set-up: the sets and their records, the order, a checkpoint to resume from, and challenge modifiers.</summary>
    public sealed class BossRushScreen : MenuScreen
    {
        private readonly List<VisualElement> _cards = new List<VisualElement>(10);
        private readonly List<RushSetDef> _cardSets = new List<RushSetDef>(10);
        private VisualElement _options;
        private Label _summary;

        protected override void BuildMenu()
        {
            Root.AddToClassList("czf-screen--dim");
            Profile p = Profile;
            MenuState.Mode = GameMode.BossRush;
            _cards.Clear(); _cardSets.Clear();

            Header("Boss Rush", true, MenuState.Coop ? "Boss after boss, no waves in between  ·  Two players" : "Boss after boss, no waves in between");
            ScrollView sv = Scroll(Root);
            VisualElement list = sv.contentContainer;
            list.Add(Text("You begin each run with a few free upgrade picks and choose more after every boss. Zen Crystals reward the first time you clear a set; every run pays Orange Coins.", "czf-small"));

            RushSetDef selected = MenuState.RushSet(p);
            VisualElement sets = El("czf-row--wrap");
            sets.style.justifyContent = Justify.FlexStart;
            sets.style.alignItems = Align.Stretch;
            list.Add(sets);
            IReadOnlyList<RushSetDef> all = RushSets.All;
            for (int i = 0; i < all.Count; i++)
            {
                VisualElement card = SetCard(p, all[i]);
                card.style.width = Wide ? Length.Percent(47) : Length.Percent(97);
                card.style.minWidth = 0;
                _cards.Add(card); _cardSets.Add(all[i]);
                sets.Add(card);
                if (all[i] == selected) FirstFocus ??= card;
            }
            Mark(selected);

            _options = Section(list, null, "czf-panel czf-panel--soft");
            FillOptions(selected);

            VisualElement mods = Section(list, "Challenge modifiers", "czf-panel czf-panel--soft");
            mods.Add(Text("Entirely optional. Each one makes the run harder and the rewards bigger.", "czf-small"));
            MenuKit.ModifierList(Ui, mods, MenuState.RushModifiers, UpdateSummary);
            _summary = Text("", "czf-text czf-gold");
            mods.Add(_summary);
            UpdateSummary();

            VisualElement footer = Footer();
            Button back = BackButton(footer);
            Button go = Btn("Choose difficulty", Continue, "czf-button--primary");
            footer.Add(go);
            FirstFocus ??= selected != null ? go : back;
            Ui.Stage?.Hide();
        }

        private VisualElement SetCard(Profile p, RushSetDef set)
        {
            bool open = RushSets.Unlocked(p, set);
            bool random = set.Id == RushSets.RandomId;
            int bosses = set.BossIds != null ? set.BossIds.Length : 0;
            string tag = set.Gauntlet ? "Gauntlet  ·  " + bosses + " bosses" : (random ? "Random draw" : bosses + " bosses");
            VisualElement card = UiKit.Card(Ui, set.Name, tag, set.Description, () => Choose(set), open ? null : "czf-card--locked");

            if (bosses > 0)
            {
                string line;
                if (bosses <= 6)
                {
                    line = "";
                    for (int i = 0; i < bosses; i++) line += (i == 0 ? "" : "  ·  ") + MenuKit.BossName(p, set.BossIds[i]);
                }
                else
                {
                    int met = 0;
                    for (int i = 0; i < bosses; i++) if (MenuKit.Boss(p, set.BossIds[i]).Seen) met++;
                    line = "You have met " + met + " of these " + bosses + " bosses so far.";
                }
                card.Add(Text(line, "czf-small czf-cyan"));
            }

            VisualElement reward = El("czf-row");
            reward.pickingMode = PickingMode.Ignore;
            Label first = Text("First clear", "czf-small");
            first.style.marginRight = 10;
            reward.Add(first);
            reward.Add(MenuKit.Cost(0, set.CrystalReward, "—"));
            card.Add(reward);

            if (!open)
            {
                card.Add(MenuKit.LockLine(LockReason(set)));
                return card;
            }
            RushRecord r = MenuKit.Rush(p, set.Id);
            if (r.Cleared)
            {
                string best = "Cleared";
                if (r.BestTime > 0f) best += "  ·  best time " + UiKit.Clock(r.BestTime);
                if (r.BestDifficulty >= 0 && r.BestDifficulty < Content.Difficulties.Count) best += "  ·  " + Content.Difficulties[r.BestDifficulty].Name;
                card.Add(MenuKit.IconLine(IconKind.Tick, best, "czf-small czf-green"));
                if (r.NoDamage) card.Add(MenuKit.IconLine(IconKind.Shield, "Flawless: cleared without losing a heart", "czf-small czf-gold"));
            }
            else card.Add(Text("Not yet cleared", "czf-small czf-muted"));
            int checkpoint = MenuState.ResumeCheckpoint(p, set);
            if (checkpoint > 0) card.Add(MenuKit.IconLine(IconKind.Clock, "Checkpoint " + checkpoint + " reached"));
            return card;
        }

        private static string LockReason(RushSetDef set)
        {
            WorldDef gate = Content.World(set.RequiresWorldId);
            return gate != null ? "Clear " + gate.Name + " to unlock " + set.Name + "." : set.Name + " is not open yet.";
        }

        private void Choose(RushSetDef set)
        {
            if (!RushSets.Unlocked(Profile, set)) { Ui.Notify(LockReason(set), true); return; }
            if (MenuState.RushSetId != set.Id) MenuState.RushResume = false;
            MenuState.RushSetId = set.Id;
            Mark(set);
            FillOptions(set);
        }

        private void Mark(RushSetDef selected)
        {
            for (int i = 0; i < _cards.Count; i++) _cards[i].EnableInClassList("czf-card--selected", _cardSets[i] == selected);
        }

        /// <summary>Order and starting point for the selected set.</summary>
        private void FillOptions(RushSetDef set)
        {
            _options.Clear();
            if (set == null)
            {
                WorldDef gate = MenuKit.RushGate(Profile);
                _options.Add(MenuKit.LockLine(gate != null ? "Clear " + gate.Name + " in the campaign to open your first Boss Rush set." : "No Boss Rush set is open yet."));
                return;
            }
            Profile p = Profile;
            _options.Add(Text(set.Name, "czf-subheading"));
            if (set.Id == RushSets.RandomId)
            {
                MenuState.RushShuffle = false;
                _options.Add(Text("A fresh random draw every time, so there is no order to shuffle.", "czf-small"));
            }
            else _options.Add(UiKit.Toggle(Ui, "Shuffle the boss order", MenuState.RushShuffle, on => MenuState.RushShuffle = on));

            int checkpoint = MenuState.ResumeCheckpoint(p, set);
            if (checkpoint <= 0) { MenuState.RushResume = false; return; }
            int nextBoss = checkpoint * BossRushDirector.CheckpointEvery + 1;
            string[] starts = { "The first boss", "Checkpoint " + checkpoint + " (boss " + nextBoss + " of " + set.BossIds.Length + ")" };
            _options.Add(UiKit.Choice(Ui, "Start from", starts, MenuState.RushResume ? 1 : 0, i => MenuState.RushResume = i == 1));
        }

        private void UpdateSummary()
        {
            if (_summary != null) _summary.text = MenuKit.ModifierSummary(MenuState.RushModifiers);
        }

        private void Continue()
        {
            RushSetDef set = MenuState.RushSet(Profile);
            if (set == null)
            {
                WorldDef gate = MenuKit.RushGate(Profile);
                Ui.Notify(gate != null ? "Clear " + gate.Name + " to open Boss Rush." : "No Boss Rush set is open yet.", true);
                return;
            }
            MenuState.RushSetId = set.Id;
            Go("difficulty");
        }

        public override bool OnBack()
        {
            Go(MenuState.Coop ? "coop" : "main");
            return true;
        }
    }
}
