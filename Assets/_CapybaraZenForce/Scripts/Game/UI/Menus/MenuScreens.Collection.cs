using System.Collections.Generic;
using CapybaraZenForce.Sim;
using UnityEngine;
using UnityEngine.UIElements;

namespace CapybaraZenForce.Game
{
    /// <summary>Shared pieces of the collection screens: read-only cards that can still be browsed with a gamepad.</summary>
    public abstract class CollectionScreen : MenuScreen
    {
        /// <summary>A card grid: one column in portrait, two in landscape.</summary>
        protected VisualElement Grid(VisualElement parent)
        {
            VisualElement grid = El("czf-row--wrap");
            grid.style.alignItems = Align.Stretch;
            parent.Add(grid);
            return grid;
        }

        /// <summary>A card that does nothing when pressed but takes the focus, so that lists scroll with the keyboard or a gamepad.</summary>
        protected VisualElement Entry(VisualElement grid, string classes)
        {
            VisualElement card = El("czf-card");
            UiKit.AddClasses(card, classes);
            card.style.width = Wide ? Length.Percent(47) : Length.Percent(97);
            card.style.minWidth = 0;
            card.focusable = true;
            card.RegisterCallback<FocusInEvent>(_ => Ui.PlayUi("ui_move"));
            grid.Add(card);
            if (FirstFocus == null) FirstFocus = card;
            return card;
        }

        /// <summary>An icon and a title on one line.</summary>
        protected static VisualElement TitleLine(IconKind icon, string title, Color? iconColour = null)
        {
            VisualElement row = El("czf-row");
            row.pickingMode = PickingMode.Ignore;
            UiIcon i = new UiIcon(icon, 40f, iconColour);
            i.style.marginRight = 12; i.style.flexShrink = 0;
            row.Add(i);
            Label t = Text(title, "czf-card__title");
            t.style.flexShrink = 1;
            row.Add(t);
            return row;
        }

        public override bool OnBack()
        {
            Go("main");
            return true;
        }
    }

    /// <summary>Every achievement with its reward, and how far along the unfinished ones are.</summary>
    public sealed class AchievementsScreen : CollectionScreen
    {
        private static readonly Color Dim = new Color(0.55f, 0.58f, 0.7f);

        protected override void BuildMenu()
        {
            Root.AddToClassList("czf-screen--dim");
            Ui.Stage?.Hide();
            Profile p = Profile;
            int total = Content.Achievements.Count, done = 0;
            for (int i = 0; i < total; i++) if (Achievements.IsDone(p, Content.Achievements[i])) done++;
            Header("Achievements", true, done + " / " + total + " completed  ·  rewards are paid automatically");

            VisualElement grid = Grid(Scroll(Root).contentContainer);
            for (int i = 0; i < total; i++) Card(grid, Content.Achievements[i]);
            Button back = BackButton(Footer());
            if (FirstFocus == null) FirstFocus = back;
        }

        private void Card(VisualElement grid, AchievementDef a)
        {
            Profile p = Profile;
            bool done = Achievements.IsDone(p, a);
            VisualElement card = Entry(grid, done ? "czf-card--legendary" : null);
            VisualElement top = El("czf-row--spread");
            top.pickingMode = PickingMode.Ignore;
            VisualElement title = done ? TitleLine(IconKind.Tick, a.Name) : TitleLine(IconKind.StarEmpty, a.Name, Dim);
            title.style.flexShrink = 1;
            top.Add(title);
            if (done) top.Add(UiKit.Chip("Completed", "czf-chip--gold"));
            card.Add(top);
            card.Add(Text(a.Description, "czf-card__body"));

            int target = Mathf.Max(1, a.Target);
            if (!done && target > 1)
            {
                int have = Mathf.Clamp(Achievements.Progress(p, a), 0, target);
                VisualElement progress = El("czf-row");
                progress.pickingMode = PickingMode.Ignore;
                progress.style.marginTop = 6;
                VisualElement bar = UiKit.Bar(have / (float)target);
                bar.style.flexGrow = 1; bar.style.marginRight = 14;
                progress.Add(bar);
                progress.Add(Text(Amount(a, have) + " / " + Amount(a, target), "czf-small"));
                card.Add(progress);
            }

            if (a.CoinReward > 0 || a.CrystalReward > 0)
            {
                VisualElement reward = El("czf-row");
                reward.pickingMode = PickingMode.Ignore;
                reward.style.marginTop = 6;
                Label l = Text(done ? "Reward paid" : "Reward", "czf-small");
                l.style.marginRight = 14;
                reward.Add(l);
                reward.Add(MenuKit.Cost(a.CoinReward, a.CrystalReward));
                card.Add(reward);
            }
            for (int i = 0; i < Content.Pilots.Count; i++)
            {
                PilotDef pilot = Content.Pilots[i];
                if (pilot.UnlockAchievementId != a.Id) continue;
                card.Add(MenuKit.IconLine(IconKind.Paw, done ? pilot.Name + " joined your pilots" : "Also brings the pilot " + pilot.Name + " to your squadron",
                    done ? "czf-small czf-gold" : "czf-small"));
            }
        }

        /// <summary>Progress in the unit of the achievement: a time for survival goals, a plain number otherwise.</summary>
        private static string Amount(AchievementDef a, int value) =>
            a.Kind == AchievementKind.SurvivalTime ? UiKit.Clock(value) : UiKit.Number(value);
    }

    /// <summary>
    /// Synergies and weapon evolutions. What has been discovered in a run is shown in full; everything else keeps
    /// its name and effect a secret and only hints at how to find it.
    /// </summary>
    public sealed class SynergyCollectionScreen : CollectionScreen
    {
        /// <summary>Whether the profile has discovered a synergy (by its id) or an evolution (by its weapon family).</summary>
        public static bool Discovered(Profile p, UpgradeDef u)
        {
            if (u.Category == UpgradeCategory.Synergy) return p.Synergies.Contains(u.Id);
            return u.Category == UpgradeCategory.Evolution && u.WeaponId != null && p.Evolutions.Contains(u.WeaponId);
        }

        private static bool Collectable(UpgradeDef u) => u.Category == UpgradeCategory.Synergy || u.Category == UpgradeCategory.Evolution;

        /// <summary>How many synergies and evolutions exist and how many of them have been discovered.</summary>
        public static void Count(Profile p, out int found, out int total)
        {
            found = 0; total = 0;
            for (int i = 0; i < Content.Upgrades.Count; i++)
            {
                UpgradeDef u = Content.Upgrades[i];
                if (!Collectable(u)) continue;
                total++;
                if (Discovered(p, u)) found++;
            }
        }

        private static void Count(Profile p, UpgradeCategory category, out int found, out int total)
        {
            found = 0; total = 0;
            for (int i = 0; i < Content.Upgrades.Count; i++)
            {
                UpgradeDef u = Content.Upgrades[i];
                if (u.Category != category) continue;
                total++;
                if (Discovered(p, u)) found++;
            }
        }

        /// <summary>What an evolution needs, straight from its definition ("3 different Orange Vulcan upgrades in one run, from level 6").</summary>
        private static string EvolutionNeeds(UpgradeDef evolution, WeaponDef weapon)
        {
            string family = weapon != null ? weapon.Name : "weapon";
            string s = evolution.RequiresFamilyUpgrades > 0
                ? evolution.RequiresFamilyUpgrades + " different " + family + " upgrades in one run"
                : "the " + family + " in a run";
            if (evolution.MinPlayerLevel > 1) s += ", from level " + evolution.MinPlayerLevel;
            return s;
        }

        /// <summary>The hint shown in place of an evolution that has not been discovered yet.</summary>
        public static string EvolutionHint(UpgradeDef evolution, WeaponDef weapon) =>
            "Evolution not yet discovered. It needs " + EvolutionNeeds(evolution, weapon) + ".";

        /// <summary>What a synergy needs, straight from its definition ("Fire and Frost with the Homing Missiles").</summary>
        private static string SynergyNeeds(UpgradeDef u)
        {
            string a = MenuKit.ElementNames(u.NeedsElementA, " or "), b = MenuKit.ElementNames(u.NeedsElementB, " or ");
            string s = a.Length > 0 && b.Length > 0 ? a + " and " + b : a.Length > 0 ? a : b;
            WeaponDef weapon = u.NeedsWeaponId != null ? Content.Weapon(u.NeedsWeaponId) : null;
            if (weapon != null) s = s.Length > 0 ? s + " with the " + weapon.Name : "the " + weapon.Name;
            return s.Length > 0 ? s : "a special combination";
        }

        protected override void BuildMenu()
        {
            Root.AddToClassList("czf-screen--dim");
            Ui.Stage?.Hide();
            Profile p = Profile;
            int found, total;
            Count(p, out found, out total);
            Header("Synergies and evolutions", true, found + " / " + total + " discovered  ·  find them by combining upgrades during a run");

            VisualElement list = Scroll(Root).contentContainer;
            Fill(list, UpgradeCategory.Synergy, "Synergies", "Two elements in one build can combine into something new.");
            Fill(list, UpgradeCategory.Evolution, "Evolutions", "Every primary weapon has a final form.");
            Button back = BackButton(Footer());
            if (FirstFocus == null) FirstFocus = back;
        }

        private void Fill(VisualElement list, UpgradeCategory category, string title, string note)
        {
            Profile p = Profile;
            int found, total;
            Count(p, category, out found, out total);
            if (total == 0) return;
            list.Add(Text(title + "  ·  " + found + " / " + total, "czf-subheading"));
            list.Add(Text(note, "czf-small"));
            VisualElement grid = Grid(list);
            for (int i = 0; i < Content.Upgrades.Count; i++)
            {
                UpgradeDef u = Content.Upgrades[i];
                if (u.Category != category) continue;
                if (category == UpgradeCategory.Synergy) SynergyCard(grid, u, Discovered(p, u));
                else EvolutionCard(grid, u, Discovered(p, u));
            }
        }

        private void SynergyCard(VisualElement grid, UpgradeDef u, bool known)
        {
            VisualElement card = Entry(grid, known ? "czf-card--synergy" : "czf-card--locked");
            if (!known)
            {
                card.Add(TitleLine(IconKind.Lock, "???"));
                card.Add(Text("Not yet discovered. Hint: combine " + SynergyNeeds(u) + " in one run.", "czf-card__body"));
                return;
            }
            card.Add(TitleLine(IconKind.Bolt, u.Name));
            card.Add(Text(u.Description, "czf-card__body"));
            card.Add(Text("Needs " + SynergyNeeds(u) + (u.MinPlayerLevel > 1 ? ", from level " + u.MinPlayerLevel : "") + ".", "czf-small czf-cyan"));
        }

        private void EvolutionCard(VisualElement grid, UpgradeDef u, bool known)
        {
            WeaponDef weapon = Content.Weapon(u.WeaponId);
            VisualElement card = Entry(grid, known ? "czf-card--legendary" : "czf-card--locked");
            if (weapon != null) card.Add(Text("Evolution of the " + weapon.Name, "czf-card__tag"));
            if (!known)
            {
                card.Add(TitleLine(IconKind.Lock, "???"));
                card.Add(Text(EvolutionHint(u, weapon), "czf-card__body"));
                return;
            }
            card.Add(TitleLine(IconKind.Star, u.Name));
            card.Add(Text(u.Description, "czf-card__body"));
            card.Add(Text("Needs " + EvolutionNeeds(u, weapon) + ".", "czf-small czf-cyan"));
        }
    }

    /// <summary>
    /// The boss collection: every boss grouped by world. Bosses that have not been met are silhouettes called
    /// "???"; the others show their record and can be viewed in each of their phases.
    /// </summary>
    public sealed class BossCollectionScreen : PickerScreen
    {
        private readonly List<Button> _phaseButtons = new List<Button>(6);
        private int _phase, _phaseBoss = -1;

        protected override string Title => "Boss collection";
        protected override int Count => Content.Bosses.Count;

        protected override string Note
        {
            get
            {
                int met = 0, beaten = 0;
                for (int i = 0; i < Content.Bosses.Count; i++)
                {
                    BossRecord r = MenuKit.Boss(Profile, Content.Bosses[i].Id);
                    if (r.Seen) met++;
                    if (r.Defeats > 0) beaten++;
                }
                return "Met " + met + " / " + Content.Bosses.Count + "  ·  defeated " + beaten + " / " + Content.Bosses.Count;
            }
        }

        protected override int InitialHighlight()
        {
            BossDef last = Content.Boss(MenuState.BossId);
            if (last != null) return last.Index;
            for (int i = 0; i < Content.Bosses.Count; i++) if (MenuKit.Boss(Profile, Content.Bosses[i].Id).Seen) return i;
            return 0;
        }

        protected override void FillPicker(VisualElement content, bool horizontal)
        {
            bool[] placed = new bool[Content.Bosses.Count];
            for (int w = 0; w < Content.Worlds.Count; w++)
            {
                VisualElement group = null;
                for (int i = 0; i < Content.Bosses.Count; i++)
                {
                    if (Content.Bosses[i].WorldId != Content.Worlds[w].Id) continue;
                    if (group == null) group = Group(content, Content.Worlds[w].Name, horizontal);
                    BossCard(group, i, horizontal);
                    placed[i] = true;
                }
            }
            VisualElement others = null;
            for (int i = 0; i < placed.Length; i++)
            {
                if (placed[i]) continue;
                if (others == null) others = Group(content, "Elsewhere", horizontal);
                BossCard(others, i, horizontal);
            }
        }

        private void BossCard(VisualElement group, int index, bool horizontal)
        {
            BossDef b = Content.Bosses[index];
            BossRecord rec = MenuKit.Boss(Profile, b.Id);
            VisualElement state = !rec.Seen ? MenuKit.LockLine("Not yet met")
                : rec.Defeats > 0 ? MenuKit.IconLine(IconKind.Tick, "Defeated", "czf-small czf-green")
                : (VisualElement)Text("Met, not yet defeated", "czf-small");
            AddCard(group, index, rec.Seen ? b.Name : "???", Role(b), state, !rec.Seen, horizontal);
        }

        private static string Role(BossDef b) => b.IsFinal ? "Final boss" : "Mid-boss";

        protected override void FillDetail(VisualElement body, VisualElement actions, int index)
        {
            BossDef b = Content.Bosses[index];
            BossRecord rec = MenuKit.Boss(Profile, b.Id);
            WorldDef world = Content.World(b.WorldId);
            MenuState.BossId = b.Id;
            _phaseButtons.Clear();
            if (index != _phaseBoss) { _phaseBoss = index; _phase = 0; }
            string where = world != null ? world.Name + "  ·  " + Role(b) : Role(b);

            if (!rec.Seen)
            {
                _phase = 0;
                body.Add(Text("???", "czf-subheading"));
                body.Add(Text(where, "czf-small czf-cyan"));
                body.Add(MenuKit.LockLine(world != null ? "You have not met this boss yet. It is waiting in " + world.Name + "."
                                                        : "You have not met this boss yet."));
                return;
            }

            body.Add(Text(b.Name, "czf-subheading"));
            if (!string.IsNullOrEmpty(b.Title)) body.Add(Text(b.Title, "czf-text czf-gold"));
            body.Add(Text(where, "czf-small czf-cyan"));
            if (!string.IsNullOrEmpty(b.Description)) body.Add(Text(b.Description, "czf-text"));
            if (!string.IsNullOrEmpty(b.IntroLine)) body.Add(Text("“" + b.IntroLine + "”", "czf-small"));

            body.Add(MenuKit.Fact("Defeated", rec.Defeats == 0 ? "Not yet" : rec.Defeats == 1 ? "Once" : UiKit.Number(rec.Defeats) + " times"));
            body.Add(MenuKit.Fact("Best time", MenuKit.TimeOrDash(rec.BestTime)));
            if (rec.BestDifficulty >= 0 && rec.BestDifficulty < Content.Difficulties.Count)
                body.Add(MenuKit.Fact("Hardest difficulty beaten", Content.Difficulties[rec.BestDifficulty].Name));
            if (rec.NoDamage) body.Add(MenuKit.IconLine(IconKind.Shield, "Flawless: beaten without losing a heart", "czf-small czf-gold"));
            if (rec.Defeats > 0 && !string.IsNullOrEmpty(b.DefeatLine)) body.Add(Text("“" + b.DefeatLine + "”", "czf-small"));

            if (b.Phases.Length < 2) return;
            _phase = Mathf.Clamp(_phase, 0, b.Phases.Length - 1);
            Label phases = Text("Phases", "czf-small");
            phases.style.marginRight = 10; phases.style.alignSelf = Align.Center;
            actions.Add(phases);
            for (int i = 0; i < b.Phases.Length; i++)
            {
                int phase = i;
                string name = string.IsNullOrEmpty(b.Phases[i].Name) ? "Phase " + (i + 1) : b.Phases[i].Name;
                Button button = Btn(name, () => ShowPhase(index, phase), "czf-button--small");
                button.EnableInClassList("czf-button--selected", i == _phase);
                _phaseButtons.Add(button);
                actions.Add(button);
            }
            ActionFocus = _phaseButtons[_phase];
        }

        private void ShowPhase(int index, int phase)
        {
            if (index != Highlight) return;
            _phase = phase;
            for (int i = 0; i < _phaseButtons.Count; i++) _phaseButtons[i].EnableInClassList("czf-button--selected", i == phase);
            Present(index);
        }

        protected override void Present(int index)
        {
            BossDef b = Content.Bosses[index];
            bool seen = MenuKit.Boss(Profile, b.Id).Seen;
            int phase = seen && b.Phases.Length > 0 ? Mathf.Clamp(_phase, 0, b.Phases.Length - 1) : 0;
            Ui.Stage?.ShowBoss(b, phase, !seen);
        }

        public override bool OnBack()
        {
            Go("main");
            return true;
        }
    }
}
