using CapybaraZenForce.Sim;
using UnityEngine;
using UnityEngine.UIElements;

namespace CapybaraZenForce.Game
{
    /// <summary>The hangar hub: the selected aircraft on the stage, its attributes and loadout, and the way into every hangar screen.</summary>
    public sealed class HangarScreen : MenuScreen
    {
        protected override void BuildMenu()
        {
            MenuState.PickSlot = 0;
            MenuState.PickReturn = "hangar";
            Profile p = Profile;
            AircraftDef a = MenuKit.SelectedAircraft(p, 0);
            PilotDef pilot = MenuKit.SelectedPilot(p, 0);

            WidePadding();
            Header("Hangar");
            VisualElement content = Split(out VisualElement window, 0.3f, 0.42f);
            MenuKit.MakeTurnable(Ui, window);
            Label hint = Text("Drag to turn the aircraft", "czf-small czf-centre");
            hint.style.position = Position.Absolute; hint.style.left = 0; hint.style.right = 0; hint.style.bottom = 0;
            window.Add(hint);

            VisualElement panel = El("czf-panel czf-grow");
            panel.style.flexBasis = 0;
            content.Add(panel);
            ScrollView sv = Scroll(panel);
            VisualElement body = sv.contentContainer;

            body.Add(Text(a.Name, "czf-subheading"));
            body.Add(Text(a.Tagline + "  ·  flown by " + pilot.Name, "czf-small czf-cyan"));
            AircraftScreen.AddAttributes(body, a);

            WeaponDef primary = Content.Weapon(Hangar.PrimaryFor(p, a.Id));
            WeaponDef secondary = Content.Weapon(a.DefaultSecondaryId);
            if (primary != null) body.Add(MenuKit.Fact("Primary weapon", primary.Name));
            if (secondary != null) body.Add(MenuKit.Fact("Secondary weapon", secondary.Name));
            body.Add(MenuKit.Fact("Special ability", a.SpecialName));
            body.Add(MenuKit.Fact("Zen ultimate", a.ZenUltimateName));

            int[] levels = p.ComponentLevels(a.Id);
            int have = 0, most = 0;
            for (int i = 0; i < Content.Components.Count; i++)
            {
                ComponentDef c = Content.Components[i];
                have += Mathf.Clamp(levels[(int)c.Kind], 0, c.MaxLevel);
                most += c.MaxLevel;
            }
            int skins = 0;
            for (int i = 0; i < Content.Skins.Count; i++) if (Content.Skins[i].AircraftId == a.Id) skins++;
            SkinDef skin = MenuKit.SelectedSkin(p, a);
            WeaponDef mounted = primary;

            VisualElement tiles = El("czf-row--wrap");
            tiles.style.justifyContent = Justify.FlexStart;
            tiles.style.alignItems = Align.Stretch;
            tiles.style.marginTop = 10;
            body.Add(tiles);
            Tile(tiles, "Aircraft", p.OwnedAircraft.Count + " of " + Content.Aircrafts.Count + " in the fleet", "aircraft", IconKind.Shield);
            Tile(tiles, "Pilot", pilot.Name, "pilot", IconKind.Paw);
            Tile(tiles, "Equipment", have + " of " + most + " upgrade levels fitted", "equipment", IconKind.Bolt);
            Tile(tiles, "Weapons", mounted != null ? mounted.Name : "Choose a primary weapon", "weapons", IconKind.Star);
            Tile(tiles, "Paint schemes", skin != null ? skin.Name : (skins > 0 ? "Factory paint  ·  " + skins + " more to collect" : "Factory paint"), "equipment", IconKind.Orange);

            VisualElement footer = Footer();
            footer.Add(Btn("Main menu", () => Go("main"), "czf-button--ghost"));
            Button launch = Btn("Launch!", () => { MenuState.Begin(GameMode.Campaign, 1); Go("worldmap"); }, "czf-button--primary");
            launch.style.minWidth = 320;
            footer.Add(launch);
            FirstFocus ??= launch;
            Ui.Stage?.ShowSelected(0);
        }

        private void Tile(VisualElement row, string title, string detail, string target, IconKind icon)
        {
            VisualElement cell = new VisualElement();
            cell.style.width = Length.Percent(50);
            cell.style.flexShrink = 0;
            VisualElement tile = MenuKit.Tile(Ui, title, detail, () => Go(target), icon);
            tile.style.minWidth = 0; tile.style.flexGrow = 1;
            cell.Add(tile);
            row.Add(cell);
        }

        public override bool OnBack()
        {
            Go("main");
            return true;
        }
    }

    /// <summary>Aircraft selection for one player slot: all aircraft, their attributes and abilities, and buying the ones that are available.</summary>
    public sealed class AircraftScreen : PickerScreen
    {
        private static int Slot => Mathf.Clamp(MenuState.PickSlot, 0, 1);

        protected override string Title => Slot == 0 ? "Choose your aircraft" : "Player 2: choose your aircraft";
        protected override int Count => Content.Aircrafts.Count;

        protected override int InitialHighlight() => MenuKit.SelectedAircraft(Profile, Slot).Index;

        protected override void FillPicker(VisualElement content, bool horizontal)
        {
            for (int i = 0; i < Content.Aircrafts.Count; i++)
            {
                AircraftDef a = Content.Aircrafts[i];
                PurchaseResult state = Hangar.CheckAircraft(Profile, a);
                VisualElement line;
                if (state == PurchaseResult.AlreadyOwned)
                    line = Profile.SelectedAircraft[Slot] == a.Id ? MenuKit.IconLine(IconKind.Tick, "Selected", "czf-small czf-green") : MenuKit.IconLine(IconKind.Shield, "In your fleet");
                else if (state == PurchaseResult.Locked) line = MenuKit.LockLine("Locked");
                else line = MenuKit.Cost(a.UnlockCost, 0);
                AddCard(content, i, a.Name, a.Tagline, line, state == PurchaseResult.Locked, horizontal);
            }
        }

        /// <summary>The five attributes and their total (every aircraft spends the same budget).</summary>
        public static void AddAttributes(VisualElement body, AircraftDef a)
        {
            body.Add(UiKit.Stat("Attack", a.Attack));
            body.Add(UiKit.Stat("Fire rate", a.FireRate));
            body.Add(UiKit.Stat("Mobility", a.Mobility));
            body.Add(UiKit.Stat("Defence", a.Defence));
            body.Add(UiKit.Stat("Special", a.Special));
            Label total = UiKit.Text("Total " + a.TotalPoints + " points", "czf-small czf-right");
            total.style.marginBottom = 8;
            body.Add(total);
        }

        protected override void FillDetail(VisualElement body, VisualElement actions, int index)
        {
            AircraftDef a = Content.Aircrafts[index];
            Profile p = Profile;
            body.Add(Text(a.Name, "czf-subheading"));
            body.Add(Text(a.Tagline, "czf-small czf-cyan"));
            body.Add(Text(a.Description, "czf-text"));
            AddAttributes(body, a);

            WeaponDef primary = Content.Weapon(Hangar.PrimaryFor(p, a.Id));
            WeaponDef secondary = Content.Weapon(a.DefaultSecondaryId);
            if (primary != null) body.Add(MenuKit.Fact("Primary weapon", primary.Name));
            if (secondary != null) body.Add(MenuKit.Fact("Secondary weapon", secondary.Name));
            body.Add(MenuKit.Fact("Special ability", a.SpecialName));
            body.Add(Text(a.SpecialDescription, "czf-small"));
            body.Add(MenuKit.Fact("Zen ultimate", a.ZenUltimateName));

            PurchaseResult state = Hangar.CheckAircraft(p, a);
            if (state == PurchaseResult.AlreadyOwned)
            {
                if (p.SelectedAircraft[Slot] == a.Id)
                    actions.Add(MenuKit.IconLine(IconKind.Tick, Slot == 0 ? "This is your aircraft" : "This is Player 2's aircraft", "czf-text czf-green", 40f));
                else
                {
                    Button fly = Btn("Fly this aircraft", () => Select(a), "czf-button--primary");
                    actions.Add(fly);
                    ActionFocus = fly;
                }
            }
            else if (state == PurchaseResult.Locked)
            {
                actions.Add(MenuKit.LockLine(LockReason(a)));
                if (a.UnlockCost > 0)
                {
                    VisualElement then = El("czf-row");
                    Label l = Text("Then", "czf-small");
                    l.style.marginLeft = 16; l.style.marginRight = 8;
                    then.Add(l);
                    then.Add(MenuKit.Cost(a.UnlockCost, 0));
                    actions.Add(then);
                }
            }
            else
            {
                actions.Add(MenuKit.Cost(a.UnlockCost, 0));
                Button buy = Btn("Buy", () => Buy(a), state == PurchaseResult.Ok ? "czf-button--primary" : null);
                actions.Add(buy);
                ActionFocus = buy;
            }
        }

        private static string LockReason(AircraftDef a)
        {
            WorldDef gate = Content.World(a.UnlockWorldId);
            return gate != null ? "Clear " + gate.Name + " to unlock the " + a.Name + "." : "The " + a.Name + " is not available yet.";
        }

        private void Select(AircraftDef a)
        {
            if (!Hangar.SelectAircraft(Profile, Slot, a.Id))
            {
                Ui.Notify("You need to own the " + a.Name + " before you can fly it.", true);
                return;
            }
            Ui.Notify(a.Name + " is ready for take-off.");
            Applied();
        }

        private void Buy(AircraftDef a)
        {
            Profile p = Profile;
            PilotDef pilot = Content.Pilot(a.DefaultPilotId);
            bool newPilot = pilot != null && !p.OwnedPilots.Contains(pilot.Id);
            PurchaseResult r = Hangar.BuyAircraft(p, a.Id);
            string bought = newPilot ? a.Name + " has joined the squadron, and " + pilot.Name + " comes along to fly it!" : a.Name + " has joined the squadron!";
            if (MenuKit.Report(Ui, p, r, bought, LockReason(a), a.UnlockCost, 0)) Applied();
        }

        protected override void Present(int index)
        {
            AircraftDef a = Content.Aircrafts[index];
            Ui.Stage?.ShowAircraft(a, MenuKit.SelectedPilot(Profile, Slot), MenuKit.SelectedSkin(Profile, a));
        }

        protected override void FillFooter(VisualElement footer)
        {
            footer.Add(Btn("Choose pilot", () => Go("pilot")));
        }

        public override bool OnBack()
        {
            Go(MenuState.PickReturn ?? "hangar");
            return true;
        }
    }

    /// <summary>Capybara pilot selection for one player slot. Pilots are a matter of taste: they all fly equally well.</summary>
    public sealed class PilotScreen : PickerScreen
    {
        private static int Slot => Mathf.Clamp(MenuState.PickSlot, 0, 1);

        protected override string Title => Slot == 0 ? "Choose your pilot" : "Player 2: choose your pilot";
        protected override string Note => "Every pilot flies equally well. Pick the one who makes you smile.";
        protected override int Count => Content.Pilots.Count;

        protected override int InitialHighlight() => MenuKit.SelectedPilot(Profile, Slot).Index;

        protected override void FillPicker(VisualElement content, bool horizontal)
        {
            for (int i = 0; i < Content.Pilots.Count; i++)
            {
                PilotDef d = Content.Pilots[i];
                PurchaseResult state = Hangar.CheckPilot(Profile, d);
                VisualElement line;
                if (state == PurchaseResult.AlreadyOwned)
                    line = Profile.SelectedPilot[Slot] == d.Id ? MenuKit.IconLine(IconKind.Tick, "Selected", "czf-small czf-green") : MenuKit.IconLine(IconKind.Paw, "In the squadron");
                else if (state == PurchaseResult.Locked) line = MenuKit.LockLine("Earned, not bought");
                else line = MenuKit.Cost(d.UnlockCost, d.UnlockCrystals);
                AddCard(content, i, d.Name, null, line, state == PurchaseResult.Locked, horizontal);
            }
        }

        protected override void FillDetail(VisualElement body, VisualElement actions, int index)
        {
            PilotDef d = Content.Pilots[index];
            Profile p = Profile;
            body.Add(Text(d.Name, "czf-subheading"));
            body.Add(Text(d.Description, "czf-text"));
            if (!string.IsNullOrEmpty(d.Quip)) body.Add(Text("“" + d.Quip + "”", "czf-text czf-gold"));

            PurchaseResult state = Hangar.CheckPilot(p, d);
            if (state != PurchaseResult.AlreadyOwned)
            {
                AchievementDef earned = Content.Achievement(d.UnlockAchievementId);
                if (earned != null) body.Add(MenuKit.IconLine(IconKind.Star, "Joins when you complete the achievement “" + earned.Name + "”: " + earned.Description));
                AircraftDef partner = PartnerAircraft(d);
                if (partner != null && !p.OwnedAircraft.Contains(partner.Id))
                    body.Add(MenuKit.IconLine(IconKind.Shield, "Also joins for free when you buy the " + partner.Name + "."));
            }

            if (state == PurchaseResult.AlreadyOwned)
            {
                if (p.SelectedPilot[Slot] == d.Id)
                    actions.Add(MenuKit.IconLine(IconKind.Tick, Slot == 0 ? d.Name + " is your pilot" : d.Name + " is Player 2's pilot", "czf-text czf-green", 40f));
                else
                {
                    Button pick = Btn("Fly with " + d.Name, () => Select(d), "czf-button--primary");
                    actions.Add(pick);
                    ActionFocus = pick;
                }
            }
            else if (state == PurchaseResult.Locked) actions.Add(MenuKit.LockLine(LockReason(d)));
            else
            {
                actions.Add(MenuKit.Cost(d.UnlockCost, d.UnlockCrystals));
                Button buy = Btn(d.UnlockCost > 0 || d.UnlockCrystals > 0 ? "Buy" : "Invite", () => Buy(d), state == PurchaseResult.Ok ? "czf-button--primary" : null);
                actions.Add(buy);
                ActionFocus = buy;
            }
        }

        /// <summary>The aircraft that brings this pilot along when it is bought.</summary>
        private static AircraftDef PartnerAircraft(PilotDef d)
        {
            for (int i = 0; i < Content.Aircrafts.Count; i++) if (Content.Aircrafts[i].DefaultPilotId == d.Id) return Content.Aircrafts[i];
            return null;
        }

        private static string LockReason(PilotDef d)
        {
            AchievementDef earned = Content.Achievement(d.UnlockAchievementId);
            return earned != null ? d.Name + " joins when you complete “" + earned.Name + "”." : d.Name + " cannot join the squadron yet.";
        }

        private void Select(PilotDef d)
        {
            if (!Hangar.SelectPilot(Profile, Slot, d.Id))
            {
                Ui.Notify(d.Name + " has not joined the squadron yet.", true);
                return;
            }
            Ui.Notify(d.Name + " climbs into the cockpit.");
            Applied();
        }

        private void Buy(PilotDef d)
        {
            PurchaseResult r = Hangar.BuyPilot(Profile, d.Id);
            if (MenuKit.Report(Ui, Profile, r, d.Name + " has joined the squadron!", LockReason(d), d.UnlockCost, d.UnlockCrystals)) Applied();
        }

        protected override void Present(int index) => Ui.Stage?.ShowPilot(Content.Pilots[index]);

        protected override void FillFooter(VisualElement footer)
        {
            footer.Add(Btn("Choose aircraft", () => Go("aircraft")));
        }

        public override bool OnBack()
        {
            Go(MenuState.PickReturn ?? "hangar");
            return true;
        }
    }
}
