using System.Collections.Generic;
using CapybaraZenForce.Sim;
using UnityEngine;
using UnityEngine.UIElements;

namespace CapybaraZenForce.Game
{
    public static partial class UiScreens
    {
        static partial void RegisterCore(UiRoot ui)
        {
            ui.Register("loading", () => new LoadingScreen());
            ui.Register("hud", () => new HudScreen());
            ui.Register("upgrade", () => new UpgradeScreen());
            ui.Register("pause", () => new PauseScreen());
            ui.Register("victory", () => new ResultsScreen(true));
            ui.Register("defeat", () => new ResultsScreen(false));
            ui.Register("results", () => new ResultsScreen(null));
        }
    }

    /// <summary>The first screen: shows the title while content, the save file and the audio bank are prepared.</summary>
    public sealed class LoadingScreen : UiScreen
    {
        private VisualElement _bar;
        private Label _hint;
        private float _t;
        private bool _left;

        private static readonly string[] Hints =
        {
            "Only the small glowing dot at the centre of your aircraft can be hit.",
            "Skim past enemy bullets to graze them and fill the Zen meter faster.",
            "Zen Mode turns nearby enemy bullets into harmless stars.",
            "Rescued animals fly alongside you for a while. Look out for their cages.",
            "Every aircraft has its own Special ability. Try them all in the hangar.",
            "Stay calm. Blast everything.",
        };

        public override void Build()
        {
            Root.AddToClassList("czf-screen--solid");
            Root.style.justifyContent = Justify.Center;
            Root.style.alignItems = Align.Center;
            Root.Add(Text("CAPYBARA", "czf-title"));
            Root.Add(Text("Space Force", "czf-heading czf-gold"));
            Root.Add(Text("Stay Calm. Blast Everything.", "czf-subheading czf-centre"));
            _bar = UiKit.Bar(0f, "czf-bar__fill--zen", "czf-bar--thick");
            _bar.style.width = Length.Percent(60); _bar.style.marginTop = 60;
            Root.Add(_bar);
            _hint = Text(Hints[Random.Range(0, Hints.Length)], "czf-text czf-centre czf-muted");
            _hint.style.marginTop = 30; _hint.style.maxWidth = 900;
            Root.Add(_hint);
            LoadStatus load = App.LastLoad != null ? App.LastLoad.Status : LoadStatus.Ok;
            if (load == LoadStatus.RecoveredFromBackup) Root.Add(Text("Your save file was damaged, so the most recent backup was restored.", "czf-small czf-centre czf-gold"));
            else if (load == LoadStatus.ResetAfterCorruption) Root.Add(Text("Your save file could not be read. A fresh profile has been started and the damaged file was kept.", "czf-small czf-centre czf-red"));
            else if (load == LoadStatus.FromNewerVersion) Root.Add(Text("This save comes from a newer version of the game. Progress will not be overwritten.", "czf-small czf-centre czf-gold"));
        }

        public override void Tick(float dt)
        {
            _t += dt;
            UiKit.SetBar(_bar, Mathf.Clamp01(_t / 1.2f));
            if (!_left && _t >= 1.3f) { _left = true; App.GoToMenu("title"); }
        }

        public override bool OnBack() => true;
    }

    /// <summary>Level-up: three (or more) upgrade cards for the player whose turn it is. The simulation is paused while this is open.</summary>
    public sealed class UpgradeScreen : UiScreen
    {
        public override bool RebuildsOnOrientationChange => true;

        public override void Build()
        {
            MissionRunner run = MissionRunner.Current;
            Root.AddToClassList("czf-screen--dim");
            Root.style.justifyContent = Justify.Center;
            if (run == null || run.Sim == null || run.ChoosingPlayer < 0) return;
            Player p = run.Sim.Players[run.ChoosingPlayer];

            string who = run.Sim.IsCoop ? "Player " + (p.Index + 1) + ": " : "";
            Root.Add(Text(who + "Choose an upgrade", "czf-heading"));
            Root.Add(Text("Level " + p.Level + "  ·  " + p.Aircraft.Name, "czf-subheading czf-centre"));

            VisualElement list = El(Ui.Landscape ? "czf-row" : "czf-col");
            list.style.justifyContent = Justify.Center;
            list.style.alignItems = Ui.Landscape ? Align.Stretch : Align.Center;
            Root.Add(list);
            for (int i = 0; i < p.Choices.Count; i++)
            {
                int option = i;
                UpgradeDef u = p.Choices[i];
                int have = p.Stacks(u);
                string tag = CategoryName(u) + "  ·  " + RarityName(u.Rarity);
                string body = u.Description;
                if (Settings.DetailedStats && !string.IsNullOrEmpty(u.Detail)) body += "\n" + u.Detail;
                string classes = UiKit.RarityClass(u.Rarity) + (u.Category == UpgradeCategory.Synergy || u.Category == UpgradeCategory.Evolution ? " czf-card--synergy" : "");
                VisualElement card = UiKit.Card(Ui, u.Name, tag, body, () => run.ChooseUpgrade(option), classes);
                card.style.width = Ui.Landscape ? 420 : Length.Percent(88);
                card.style.minHeight = Ui.Landscape ? 340 : 200;
                if (u.MaxStacks > 1) card.Add(Text(have > 0 ? "Level " + have + " to " + (have + 1) + " of " + u.MaxStacks : "New  ·  up to level " + u.MaxStacks, "czf-small czf-cyan"));
                else if (u.Category == UpgradeCategory.NewSecondary) card.Add(Text("New secondary weapon", "czf-small czf-cyan"));
                else if (u.Category == UpgradeCategory.Evolution) card.Add(Text("Weapon evolution", "czf-small czf-gold"));
                else if (u.Category == UpgradeCategory.Synergy) card.Add(Text("Synergy", "czf-small czf-gold"));
                list.Add(card);
                if (i == 0) FirstFocus = card;
            }

            VisualElement footer = El("czf-row");
            footer.style.justifyContent = Justify.Center;
            Root.Add(footer);
            if (p.RerollsLeft > 0)
                footer.Add(Btn("Reroll (" + p.RerollsLeft + " left)", () => { if (run.Reroll()) Ui.Refresh("upgrade"); }, "czf-button--ghost"));
            if (p.Owned.Count > 0)
            {
                Label owned = Text("Build: " + BuildSummary(p), "czf-small czf-centre czf-muted");
                owned.style.maxWidth = 980; owned.style.whiteSpace = WhiteSpace.Normal;
                Root.Add(owned);
            }
        }

        public override bool OnBack() => true;      // a choice must be made

        internal static string CategoryName(UpgradeDef u)
        {
            switch (u.Category)
            {
                case UpgradeCategory.Primary: return "Primary weapon";
                case UpgradeCategory.Secondary: return "Secondary weapon";
                case UpgradeCategory.NewSecondary: return "New weapon";
                case UpgradeCategory.Perk: return "Perk";
                case UpgradeCategory.Core: return "Elemental core";
                case UpgradeCategory.Synergy: return "Synergy";
                case UpgradeCategory.Evolution: return "Evolution";
                case UpgradeCategory.Survival: return "Survival";
                default: return "Bonus";
            }
        }

        internal static string RarityName(Rarity r)
        {
            switch (r) { case Rarity.Rare: return "Rare"; case Rarity.Epic: return "Epic"; case Rarity.Legendary: return "Legendary"; default: return "Common"; }
        }

        internal static string BuildSummary(Player p)
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder(160);
            for (int i = 0; i < p.Owned.Count; i++)
            {
                UpgradeDef u = p.Owned[i];
                if (sb.Length > 0) sb.Append(",  ");
                sb.Append(u.Name);
                int n = p.Stacks(u);
                if (n > 1) sb.Append(" ×").Append(n);
            }
            return sb.ToString();
        }
    }

    /// <summary>Pause: resume, restart, settings, bank (endless modes, between segments) and quit, with the objectives and the current build.</summary>
    public sealed class PauseScreen : UiScreen
    {
        public override bool RebuildsOnOrientationChange => true;

        public override void Build()
        {
            MissionRunner run = MissionRunner.Current;
            Root.AddToClassList("czf-screen--dim");
            Root.style.justifyContent = Justify.Center;
            Root.style.alignItems = Align.Center;
            Root.Add(Text("Paused", "czf-heading"));
            if (run == null || run.Sim == null) { Root.Add(Btn("Main menu", () => App.GoToMenu("main"), "czf-button--primary")); return; }
            GameSim sim = run.Sim;

            VisualElement panel = El("czf-panel");
            panel.style.width = Ui.Landscape ? 760 : Length.Percent(88);
            Root.Add(panel);
            string where = sim.Config.Mode == GameMode.Campaign ? sim.World.Name
                : (sim.Config.Mode == GameMode.Survival ? "Survival  ·  wave " + (sim.Director.Segment + 1) : "Boss Rush  ·  boss " + (sim.Stats.BossesDefeated + 1));
            panel.Add(Text(where + "  ·  " + UiKit.DifficultyName(sim.Config.Difficulty), "czf-subheading czf-centre"));

            if (sim.Config.Mode == GameMode.Campaign && sim.World.Objectives != null)
            {
                for (int i = 0; i < sim.World.Objectives.Length; i++)
                {
                    bool done = i < sim.Stats.ObjectivesDone.Length && sim.Stats.ObjectivesDone[i];
                    VisualElement row = El("czf-row");
                    row.Add(new UiIcon(done ? IconKind.Star : IconKind.StarEmpty, 34f));
                    Label l = Text(sim.World.Objectives[i].Text, done ? "czf-small czf-gold" : "czf-small");
                    l.style.whiteSpace = WhiteSpace.Normal; l.style.flexShrink = 1;
                    row.Add(l);
                    panel.Add(row);
                }
            }
            for (int i = 0; i < sim.Players.Length; i++)
            {
                Player p = sim.Players[i];
                if (p.Owned.Count == 0) continue;
                Label build = Text((sim.IsCoop ? "Player " + (i + 1) + ": " : "Build: ") + UpgradeScreen.BuildSummary(p), "czf-small czf-muted");
                build.style.whiteSpace = WhiteSpace.Normal;
                panel.Add(build);
            }

            Button resume = Btn("Resume", () => run.Resume(), "czf-button--primary czf-button--wide");
            Root.Add(resume);
            FirstFocus = resume;
            if (run.CanBank) Root.Add(Btn("Bank rewards and finish", () => run.Bank(), "czf-button--wide"));
            Root.Add(Btn("Settings", () => Ui.Push("settings"), "czf-button--wide"));
            Root.Add(Btn("Restart mission", () => run.Restart(), "czf-button--wide"));
            Root.Add(Btn("Quit to main menu", () => run.Abandon(), "czf-button--danger czf-button--wide"));
            if (sim.Config.Mode != GameMode.Campaign)
                Root.Add(Text("Quitting here keeps nothing from this run. Use \"Bank rewards\" between waves to keep what you have earned.", "czf-small czf-centre czf-muted"));
        }

        public override bool OnBack() { MissionRunner.Current?.Resume(); return true; }
    }

    /// <summary>
    /// Victory, defeat and the plain results view: rank, stars, score, time, objectives, the reward breakdown and
    /// everything the run unlocked. Rewards have already been applied to the profile when this opens.
    /// </summary>
    public sealed class ResultsScreen : UiScreen
    {
        private readonly bool? _victory;
        public ResultsScreen(bool? victory) { _victory = victory; }
        public override bool RebuildsOnOrientationChange => true;

        public override void Build()
        {
            MissionReport r = App.LastReport;
            MissionRequest req = App.LastMission;
            Root.AddToClassList("czf-screen--dim");
            if (r == null)
            {
                Root.Add(Text("No results yet", "czf-heading"));
                Button home = Btn("Main menu", () => App.GoToMenu("main"), "czf-button--primary");
                Root.Add(home); FirstFocus = home;
                return;
            }
            bool won = _victory ?? r.Victory;
            bool endless = r.Mode == GameMode.Survival;
            string title = endless ? "Run complete" : (won ? "Mission complete!" : "Mission failed");
            Label head = Text(title, "czf-heading " + (won || endless ? "czf-gold" : "czf-red"));
            Root.Add(head);

            WorldDef world = Content.World(r.WorldId);
            string where = r.Mode == GameMode.Campaign && world != null ? world.Name : (r.Mode == GameMode.Survival ? "Survival" : "Boss Rush");
            Root.Add(Text(where + "  ·  " + UiKit.DifficultyName(r.Difficulty) + (r.Coop ? "  ·  Co-op" : ""), "czf-subheading czf-centre"));
            if (!won && !endless) Root.Add(Text("Every pilot has days like this. Take a breath, pick an upgrade in the hangar and try again.", "czf-text czf-centre czf-muted"));

            ScrollView sv = new ScrollView(ScrollViewMode.Vertical);
            sv.AddToClassList("czf-scroll");
            Root.Add(sv);
            VisualElement body = sv.contentContainer;
            body.style.alignItems = Align.Center;

            // ---- rating ----
            VisualElement rating = El("czf-panel czf-panel--accent");
            rating.style.width = Ui.Landscape ? 900 : Length.Percent(92);
            body.Add(rating);
            VisualElement top = El("czf-row czf-row--spread");
            rating.Add(top);
            VisualElement stars = El("czf-row");
            for (int i = 0; i < 3; i++) stars.Add(new UiIcon(i < r.Stars ? IconKind.Star : IconKind.StarEmpty, 72f));
            top.Add(stars);
            if (!string.IsNullOrEmpty(r.Rank)) top.Add(Text("Rank " + r.Rank, "czf-title"));
            rating.Add(Line("Score", UiKit.Number(r.Score) + (r.NewBestScore ? "   New best!" : "")));
            rating.Add(Line("Time", UiKit.Clock(r.Time) + (r.NewBestTime ? "   New best!" : "")));
            if (r.Mode == GameMode.Campaign)
            {
                rating.Add(Line("Enemies defeated", Mathf.RoundToInt(r.KillPercent) + "%"));
                rating.Add(Line("Animals rescued", Mathf.RoundToInt(r.RescuePercent) + "%"));
            }
            rating.Add(Line("Hits taken", r.DamageTaken.ToString()));

            // ---- objectives ----
            if (world != null && r.Mode == GameMode.Campaign && world.Objectives != null && world.Objectives.Length > 0)
            {
                VisualElement obj = El("czf-panel");
                obj.style.width = rating.style.width;
                obj.Add(Text("Objectives  " + r.ObjectivesDone + " / " + r.ObjectivesTotal, "czf-subheading"));
                for (int i = 0; i < world.Objectives.Length; i++)
                {
                    bool done = i < r.Objectives.Length && r.Objectives[i];
                    VisualElement row = El("czf-row");
                    row.Add(new UiIcon(done ? IconKind.Tick : IconKind.StarEmpty, 34f));
                    Label l = Text(world.Objectives[i].Text, done ? "czf-small czf-green" : "czf-small czf-muted");
                    l.style.whiteSpace = WhiteSpace.Normal; l.style.flexShrink = 1;
                    row.Add(l);
                    obj.Add(row);
                }
                body.Add(obj);
            }

            // ---- rewards ----
            VisualElement rew = El("czf-panel");
            rew.style.width = rating.style.width;
            rew.Add(Text("Rewards", "czf-subheading"));
            if (r.CoinsCollected > 0) rew.Add(Line("Orange Coins collected", "+" + UiKit.Number(r.CoinsCollected)));
            if (r.CoinsClear > 0) rew.Add(Line(r.Mode == GameMode.Campaign ? "Mission bonus" : "Run bonus", "+" + UiKit.Number(r.CoinsClear)));
            if (r.CoinsObjectives > 0) rew.Add(Line("Objectives", "+" + UiKit.Number(r.CoinsObjectives)));
            if (r.CoinsFirstClear > 0) rew.Add(Line("First clear", "+" + UiKit.Number(r.CoinsFirstClear)));
            if (r.CoinsAchievements > 0) rew.Add(Line("Achievements", "+" + UiKit.Number(r.CoinsAchievements)));
            VisualElement totals = El("czf-row czf-row--spread");
            VisualElement coin = El("czf-row"); coin.Add(new UiIcon(IconKind.Coin, 44f)); coin.Add(Text(UiKit.Number(r.CoinsTotal), "czf-subheading czf-gold"));
            VisualElement crystal = El("czf-row"); crystal.Add(new UiIcon(IconKind.Crystal, 44f)); crystal.Add(Text(UiKit.Number(r.CrystalsTotal), "czf-subheading czf-cyan"));
            totals.Add(coin); totals.Add(crystal);
            rew.Add(totals);
            if (App.SaveFailed) rew.Add(Text("Progress could not be written to disk. It will be saved again when you return to the menu.", "czf-small czf-red"));
            body.Add(rew);

            // ---- unlocks ----
            List<string> news = new List<string>();
            if (r.NewFragment && world != null) news.Add("Zen Orange fragment recovered: " + world.FragmentName);
            if (!string.IsNullOrEmpty(r.NewWorldId)) { WorldDef next = Content.World(r.NewWorldId); if (next != null) news.Add("New world open: " + next.Name); }
            for (int i = 0; i < r.NowAvailableAircraft.Count; i++) { AircraftDef a = Content.Aircraft(r.NowAvailableAircraft[i]); if (a != null) news.Add("Now in the hangar: " + a.Name); }
            for (int i = 0; i < r.NewPilots.Count; i++) { PilotDef pd = Content.Pilot(r.NewPilots[i]); if (pd != null) news.Add("New pilot: " + pd.Name); }
            for (int i = 0; i < r.NewBosses.Count; i++) { BossDef b = Content.Boss(r.NewBosses[i]); if (b != null) news.Add("Boss collection: " + b.Name); }
            for (int i = 0; i < r.NewSynergies.Count; i++) { UpgradeDef u = Content.Upgrade(r.NewSynergies[i]); if (u != null) news.Add("Synergy discovered: " + u.Name); }
            for (int i = 0; i < r.NewAchievements.Count; i++) { AchievementDef a = Content.Achievement(r.NewAchievements[i]); if (a != null) news.Add("Achievement: " + a.Name); }
            if (news.Count > 0)
            {
                VisualElement un = El("czf-panel czf-panel--soft");
                un.style.width = rating.style.width;
                un.Add(Text("New", "czf-subheading czf-gold"));
                for (int i = 0; i < news.Count; i++)
                {
                    Label l = Text(news[i], "czf-small");
                    l.style.whiteSpace = WhiteSpace.Normal;
                    un.Add(l);
                }
                body.Add(un);
            }

            // ---- actions ----
            VisualElement footer = El("czf-row--wrap");
            footer.style.justifyContent = Justify.Center;
            Root.Add(footer);
            Button first;
            if (won && r.Mode == GameMode.Campaign)
            {
                first = Btn("Continue", () => App.GoToMenu("worldmap"), "czf-button--primary");
                footer.Add(first);
                if (req != null) footer.Add(Btn("Play again", () => App.StartMission(req.Clone())));
            }
            else
            {
                first = Btn(endless || won ? "Play again" : "Try again", () => { if (req != null) App.StartMission(req.Clone()); else App.GoToMenu("main"); }, "czf-button--primary");
                footer.Add(first);
            }
            footer.Add(Btn("Hangar", () => App.GoTo(GameApp.SceneHangar)));
            footer.Add(Btn("Main menu", () => App.GoToMenu("main"), "czf-button--ghost"));
            FirstFocus = first;
        }

        public override bool OnBack() { App.GoToMenu("main"); return true; }

        private static VisualElement Line(string label, string value)
        {
            VisualElement row = El("czf-row czf-row--spread");
            row.Add(Text(label, "czf-text"));
            row.Add(Text(value, "czf-text czf-right"));
            return row;
        }
    }
}
