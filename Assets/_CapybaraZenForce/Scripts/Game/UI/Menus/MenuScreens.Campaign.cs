using System.Collections.Generic;
using CapybaraZenForce.Sim;
using UnityEngine;
using UnityEngine.UIElements;

namespace CapybaraZenForce.Game
{
    /// <summary>The campaign's worlds in order, with what has been achieved in each. Opening a world leads to its briefing.</summary>
    public sealed class WorldMapScreen : MenuScreen
    {
        protected override void BuildMenu()
        {
            Root.AddToClassList("czf-screen--dim");
            Profile p = Profile;
            MenuState.Mode = GameMode.Campaign;
            int count = Content.Worlds.Count;
            Header("Campaign", true, "Worlds cleared " + p.WorldsCleared + " / " + count + "  ·  Zen Orange fragments " + p.Fragments + " / " + count
                                     + (MenuState.Coop ? "  ·  Two players" : ""));

            ScrollView sv = Scroll(Root);
            VisualElement list = sv.contentContainer;
            if (Wide) { list.style.flexDirection = FlexDirection.Row; list.style.flexWrap = Wrap.Wrap; list.style.justifyContent = Justify.Center; }

            // Focus the world the player was looking at while it is still to be cleared, otherwise the next one to clear.
            WorldDef focus = null;
            WorldDef last = Content.World(MenuState.WorldId);
            if (last != null && p.WorldUnlocked(last) && !p.WorldCleared(last.Id)) focus = last;
            for (int i = 0; i < count && focus == null; i++)
                if (p.WorldUnlocked(Content.Worlds[i]) && !p.WorldCleared(Content.Worlds[i].Id)) focus = Content.Worlds[i];
            if (focus == null) focus = last != null && p.WorldUnlocked(last) ? last : Content.Worlds[0];

            VisualElement focusCard = null;
            for (int i = 0; i < count; i++)
            {
                WorldDef w = Content.Worlds[i];
                VisualElement card = WorldCard(w, p.WorldUnlocked(w));
                card.style.width = Wide ? Length.Percent(47) : Length.Percent(97);
                card.style.minWidth = 0;
                list.Add(card);
                if (w == focus) focusCard = card;
            }
            VisualElement footer = Footer();
            Button back = BackButton(footer);
            FirstFocus = focusCard ?? (Focusable)back;
            MenuKit.KeepInView(sv, focusCard);
            Ui.Stage?.Hide();
        }

        private VisualElement WorldCard(WorldDef w, bool open)
        {
            WorldRecord rec = MenuKit.World(Profile, w.Id);
            string tag = "World " + (w.Index + 1) + "  ·  " + w.Subtitle;
            VisualElement card = UiKit.Card(Ui, w.Name, tag, null, () => Open(w), open ? (rec.AnyClear ? null : "czf-card--selected") : "czf-card--locked");
            if (!open)
            {
                card.Add(MenuKit.LockLine(LockReason(w)));
                return card;
            }
            VisualElement top = El("czf-row--spread");
            top.pickingMode = PickingMode.Ignore;
            top.Add(MenuKit.Stars(rec.TopStars));
            if (!string.IsNullOrEmpty(rec.BestRank)) top.Add(Text("Best rank " + rec.BestRank, "czf-small czf-gold"));
            card.Add(top);

            VisualElement chips = El("czf-row");
            chips.pickingMode = PickingMode.Ignore;
            chips.style.flexWrap = Wrap.Wrap;
            for (int d = 0; d < rec.Cleared.Length && d < Content.Difficulties.Count; d++)
                if (rec.Cleared[d]) chips.Add(UiKit.Chip(Content.Difficulties[d].Name, "czf-chip--gold"));
            if (!rec.AnyClear) chips.Add(UiKit.Chip("Not yet cleared"));
            if (rec.CoopCleared) chips.Add(UiKit.Chip("Co-op", "czf-chip--crystal"));
            card.Add(chips);

            string fragment = string.IsNullOrEmpty(w.FragmentName) ? "Zen Orange fragment" : w.FragmentName;
            card.Add(rec.Fragment ? MenuKit.IconLine(IconKind.Orange, fragment + " recovered", "czf-small czf-gold")
                                  : MenuKit.IconLine(IconKind.Orange, fragment + " still to find", "czf-small czf-muted", 34f, new Color(0.55f, 0.58f, 0.7f)));
            return card;
        }

        private static string LockReason(WorldDef w)
        {
            WorldDef before = w.Index > 0 ? Content.Worlds[w.Index - 1] : null;
            return before != null ? "Clear " + before.Name + " to open " + w.Name + "." : w.Name + " is not open yet.";
        }

        private void Open(WorldDef w)
        {
            if (!Profile.WorldUnlocked(w)) { Ui.Notify(LockReason(w), true); return; }
            MenuState.WorldId = w.Id;
            Go("mission");
        }

        public override bool OnBack()
        {
            Go(MenuState.Coop ? "coop" : "main");
            return true;
        }
    }

    /// <summary>Mission briefing for the chosen world: the story so far, its bosses, objectives and the player's records.</summary>
    public sealed class MissionBriefingScreen : MenuScreen
    {
        protected override void BuildMenu()
        {
            Profile p = Profile;
            WorldDef w = MenuState.World;
            WorldRecord rec = MenuKit.World(p, w.Id);
            bool open = p.WorldUnlocked(w);
            MenuState.Mode = GameMode.Campaign;

            WidePadding();
            Header(w.Name, false, "World " + (w.Index + 1) + "  ·  " + w.Subtitle + (MenuState.Coop ? "  ·  Two players" : ""));
            VisualElement content = Split(out VisualElement window, 0.25f, 0.4f);
            MenuKit.MakeTurnable(Ui, window);
            VisualElement panel = El("czf-panel czf-grow");
            panel.style.flexBasis = 0;
            content.Add(panel);
            ScrollView sv = Scroll(panel);
            VisualElement body = sv.contentContainer;

            body.Add(Text(w.Description, "czf-text"));
            if (w.Story.Length > 0) body.Add(Text(w.Story[0], "czf-text czf-gold"));

            if (w.MechanicNotes.Length > 0)
            {
                body.Add(Text("What to expect", "czf-subheading"));
                for (int i = 0; i < w.MechanicNotes.Length; i++) body.Add(MenuKit.IconLine(IconKind.Paw, w.MechanicNotes[i]));
            }

            BossDef mid = Content.Boss(w.MidBossId), final = Content.Boss(w.FinalBossId);
            body.Add(Text("Bosses", "czf-subheading"));
            BossLine(body, mid, "Mid-boss");
            BossLine(body, final, "Final boss");

            if (w.Objectives.Length > 0)
            {
                body.Add(Text("Objectives", "czf-subheading"));
                for (int i = 0; i < w.Objectives.Length; i++)
                {
                    bool done = (rec.ObjectivesMask & (1 << i)) != 0;
                    body.Add(MenuKit.IconLine(done ? IconKind.Tick : IconKind.StarEmpty, w.Objectives[i].Text, done ? "czf-small czf-green" : "czf-small"));
                }
            }

            body.Add(Text("Rewards", "czf-subheading"));
            VisualElement bonus = El("czf-row--spread");
            bonus.Add(Text("Mission bonus", "czf-small"));
            bonus.Add(MenuKit.Cost(w.CoinReward, 0, "—"));
            body.Add(bonus);
            string fragment = string.IsNullOrEmpty(w.FragmentName) ? "Zen Orange fragment" : w.FragmentName;
            body.Add(rec.Fragment ? MenuKit.IconLine(IconKind.Orange, fragment + " recovered", "czf-small czf-gold")
                                  : MenuKit.IconLine(IconKind.Orange, "The " + fragment + " is waiting beyond the final boss."));
            for (int i = 0; i < Content.Aircrafts.Count; i++)
            {
                AircraftDef a = Content.Aircrafts[i];
                if (a.UnlockWorldId != w.Id || p.OwnedAircraft.Contains(a.Id)) continue;
                body.Add(MenuKit.IconLine(IconKind.Shield, rec.AnyClear ? "The " + a.Name + " is waiting for you in the hangar." : "Clearing this world makes the " + a.Name + " available in the hangar."));
            }

            body.Add(Text("Your records", "czf-subheading"));
            for (int d = 0; d < Content.Difficulties.Count && d < rec.Cleared.Length; d++)
            {
                VisualElement row = El("czf-setting");
                row.Add(Text(Content.Difficulties[d].Name, "czf-setting__label"));
                if (rec.Cleared[d])
                {
                    VisualElement right = El("czf-row");
                    right.Add(MenuKit.Stars(rec.BestStars[d], 3, 30f));
                    Label score = Text(UiKit.Number(rec.BestScore[d]), "czf-small czf-gold");
                    score.style.marginLeft = 14; score.style.marginRight = 14;
                    right.Add(score);
                    right.Add(new UiIcon(IconKind.Clock, 30f));
                    right.Add(Text(MenuKit.TimeOrDash(rec.BestTime[d]), "czf-small"));
                    row.Add(right);
                }
                else row.Add(Text("Not yet cleared", "czf-small czf-muted"));
                body.Add(row);
            }
            if (!string.IsNullOrEmpty(rec.BestRank)) body.Add(MenuKit.Fact("Best rank", rec.BestRank));
            if (rec.Plays > 0) body.Add(MenuKit.Fact("Missions flown here", UiKit.Number(rec.Plays), "czf-small"));

            VisualElement footer = Footer();
            Button back = BackButton(footer);
            if (open)
            {
                Button go = Btn("Choose difficulty", () => Go("difficulty"), "czf-button--primary");
                footer.Add(go);
                FirstFocus = go;
            }
            else
            {
                footer.Add(MenuKit.LockLine(w.Name + " is not open yet."));
                FirstFocus = back;
            }
            if (final != null) Ui.Stage?.ShowBoss(final, 0, !MenuKit.Boss(p, final.Id).Seen);
            else Ui.Stage?.Hide();
        }

        private void BossLine(VisualElement body, BossDef boss, string role)
        {
            if (boss == null) return;
            BossRecord r = MenuKit.Boss(Profile, boss.Id);
            VisualElement row = El("czf-setting");
            VisualElement text = El("czf-col");
            text.style.flexShrink = 1;
            text.Add(Text(role, "czf-card__tag"));
            text.Add(Text(r.Seen ? boss.Name : "???", "czf-text"));
            text.Add(Text(r.Seen ? boss.Title : "You have not met this one yet.", "czf-small"));
            row.Add(text);
            if (r.Defeats > 0) row.Add(MenuKit.IconLine(IconKind.Tick, "Defeated", "czf-small czf-green"));
            else if (!r.Seen) row.Add(new UiIcon(IconKind.Lock, 40f));
            body.Add(row);
        }

        public override bool OnBack()
        {
            Go("worldmap");
            return true;
        }
    }

    /// <summary>The four difficulties, then the start of whichever mission the menus have put together.</summary>
    public sealed class DifficultyScreen : MenuScreen
    {
        private readonly List<VisualElement> _cards = new List<VisualElement>(4);
        private Button _start;
        private int _selected = -1;

        protected override void BuildMenu()
        {
            Root.AddToClassList("czf-screen--dim");
            Profile p = Profile;
            int count = Content.Difficulties.Count;
            if (_selected < 0) _selected = Mathf.Clamp(Settings.LastDifficulty, 0, count - 1);
            _cards.Clear();

            Root.Add(Text("Choose difficulty", "czf-heading"));
            Root.Add(Text(Summary(p), "czf-subheading czf-centre"));
            string[] modifiers = MenuState.ActiveModifiers();
            RunRules rules = RunRules.From(modifiers);

            ScrollView sv = Scroll(Root);
            VisualElement list = sv.contentContainer;
            if (Wide) { list.style.flexDirection = FlexDirection.Row; list.style.flexWrap = Wrap.Wrap; list.style.justifyContent = Justify.Center; list.style.alignItems = Align.Stretch; }
            for (int i = 0; i < count; i++)
            {
                int index = i;
                DifficultyDef d = Content.Difficulties[i];
                VisualElement card = UiKit.Card(Ui, d.Name, d.Audience, d.Description, () => Select(index));
                card.style.width = Wide ? Length.Percent(23) : Length.Percent(97);
                card.style.minWidth = 0;

                int hearts = rules.MaxHpOverride > 0 ? rules.MaxHpOverride : d.PlayerHealth;
                VisualElement health = MenuKit.Hearts(hearts);
                health.style.marginTop = 8;
                if (!rules.NoShields) for (int s = 0; s < d.StartShields; s++) health.Add(new UiIcon(IconKind.Shield, 34f));
                card.Add(health);

                VisualElement chips = El("czf-row");
                chips.pickingMode = PickingMode.Ignore;
                chips.style.flexWrap = Wrap.Wrap;
                chips.Add(UiKit.Chip("Score " + MenuKit.Times(d.ScoreMul)));
                chips.Add(UiKit.Chip("Rewards " + MenuKit.Times(d.RewardMul * rules.RewardMul), "czf-chip--gold"));
                card.Add(chips);
                VisualElement record = Record(p, d);
                if (record != null) card.Add(record);
                _cards.Add(card);
                list.Add(card);
            }
            if (modifiers.Length > 0)
            {
                Label note = Text("Hearts, shields and rewards above include your challenge modifiers.", "czf-small czf-centre");
                note.style.flexShrink = 0;
                Root.Add(note);
            }

            VisualElement footer = Footer();
            BackButton(footer);
            _start = Btn("", Start, "czf-button--primary");
            _start.style.minWidth = 420;
            footer.Add(_start);
            Mark();
            FirstFocus = _cards.Count > 0 ? _cards[_selected] : (Focusable)_start;
            if (_cards.Count > 0) MenuKit.KeepInView(sv, _cards[_selected]);
            Ui.Stage?.Hide();
        }

        /// <summary>What is about to start, in one line.</summary>
        private static string Summary(Profile p)
        {
            string s;
            switch (MenuState.Mode)
            {
                case GameMode.Survival:
                    s = "Survival  ·  " + MenuState.SurvivalWorld(p).Name;
                    break;
                case GameMode.BossRush:
                {
                    RushSetDef set = MenuState.RushSet(p);
                    s = "Boss Rush" + (set != null ? "  ·  " + set.Name : "");
                    int checkpoint = MenuState.RushResume ? MenuState.ResumeCheckpoint(p, set) : 0;
                    if (checkpoint > 0) s += "  ·  from checkpoint " + checkpoint;
                    break;
                }
                default:
                    s = MenuState.World.Name;
                    break;
            }
            return MenuState.Coop ? s + "  ·  Two players" : s;
        }

        /// <summary>What the player has already achieved at this difficulty in the pending mode (null when nothing yet).</summary>
        private static VisualElement Record(Profile p, DifficultyDef d)
        {
            int level = (int)d.Level;
            switch (MenuState.Mode)
            {
                case GameMode.Survival:
                {
                    SurvivalRecord r = level >= 0 && level < p.Survival.Length ? p.Survival[level] : null;
                    return r != null && r.BestTime > 0f ? MenuKit.IconLine(IconKind.Clock, "Best time " + UiKit.Clock(r.BestTime)) : null;
                }
                case GameMode.BossRush:
                {
                    RushSetDef set = MenuState.RushSet(p);
                    RushRecord r = set != null ? MenuKit.Rush(p, set.Id) : null;
                    return r != null && r.Cleared && r.BestDifficulty >= level ? MenuKit.IconLine(IconKind.Tick, "Set cleared", "czf-small czf-green") : null;
                }
                default:
                {
                    WorldRecord r = MenuKit.World(p, MenuState.World.Id);
                    if (level < 0 || level >= r.Cleared.Length || !r.Cleared[level]) return null;
                    VisualElement row = MenuKit.IconLine(IconKind.Tick, "Cleared", "czf-small czf-green");
                    VisualElement stars = MenuKit.Stars(r.BestStars[level], 3, 30f);
                    stars.style.marginLeft = 12;
                    row.Add(stars);
                    return row;
                }
            }
        }

        private void Select(int index)
        {
            _selected = Mathf.Clamp(index, 0, _cards.Count - 1);
            Settings.LastDifficulty = (int)Content.Difficulties[_selected].Level;
            Mark();
            _start?.Focus();
        }

        private void Mark()
        {
            for (int i = 0; i < _cards.Count; i++) _cards[i].EnableInClassList("czf-card--selected", i == _selected);
            if (_start != null && _selected >= 0 && _selected < Content.Difficulties.Count) _start.text = "Start on " + Content.Difficulties[_selected].Name;
        }

        private void Start()
        {
            string blocked = MenuState.Blocked(Profile);
            if (blocked != null) { Ui.Notify(blocked, true); return; }
            App.StartMission(MenuState.BuildRequest(Profile, Content.Difficulties[_selected].Level));
        }

        public override bool OnBack()
        {
            Go(MenuState.Mode == GameMode.Survival ? "survival" : MenuState.Mode == GameMode.BossRush ? "bossrush" : "mission");
            return true;
        }
    }
}
