using CapybaraZenForce.Sim;
using UnityEngine;
using UnityEngine.UIElements;

namespace CapybaraZenForce.Game
{
    /// <summary>Shared frame of the two loadout screens: the slot's aircraft on the stage beside one scrolling list.</summary>
    public abstract class LoadoutScreen : MenuScreen
    {
        protected static int Slot => Mathf.Clamp(MenuState.PickSlot, 0, 1);
        protected AircraftDef Aircraft;
        protected PilotDef Pilot;

        protected abstract string Title { get; }
        protected abstract void Fill(VisualElement list);

        protected sealed override void BuildMenu()
        {
            Aircraft = MenuKit.SelectedAircraft(Profile, Slot);
            Pilot = MenuKit.SelectedPilot(Profile, Slot);
            WidePadding();
            Header(Title, true, Slot == 0 ? Aircraft.Name : "Player 2  ·  " + Aircraft.Name);
            VisualElement content = Split(out VisualElement window, 0.24f, 0.38f);
            MenuKit.MakeTurnable(Ui, window);
            ScrollView sv = Scroll(content);
            Fill(sv.contentContainer);
            VisualElement footer = Footer();
            Button back = BackButton(footer);
            FirstFocus ??= back;
            ShowAircraft();
        }

        /// <summary>The aircraft as it will fly (its selected paint scheme).</summary>
        protected void ShowAircraft() => Ui.Stage?.ShowAircraft(Aircraft, Pilot, MenuKit.SelectedSkin(Profile, Aircraft));

        public override bool OnBack()
        {
            Go(MenuState.PickReturn ?? "hangar");
            return true;
        }
    }

    /// <summary>Permanent component upgrades and paint schemes for the selected aircraft.</summary>
    public sealed class EquipmentScreen : LoadoutScreen
    {
        protected override string Title => "Equipment";

        protected override void Fill(VisualElement list)
        {
            Profile p = Profile;
            AircraftDef a = Aircraft;
            list.Add(Text("Upgrades stay with the " + a.Name + " for good. They are small, steady boosts; the big changes come from the upgrades you pick during a mission.", "czf-small"));

            // ---- components ----
            int[] levels = p.ComponentLevels(a.Id);
            for (int i = 0; i < Content.Components.Count; i++)
            {
                ComponentDef c = Content.Components[i];
                int level = Mathf.Clamp(levels[(int)c.Kind], 0, c.MaxLevel);
                int cost = Hangar.ComponentCost(p, a.Id, c.Kind);
                VisualElement panel = El("czf-panel czf-panel--soft");
                list.Add(panel);

                VisualElement head = El("czf-row--spread");
                head.Add(Text(c.Name, "czf-card__title"));
                head.Add(Text("Level " + level + " / " + c.MaxLevel, "czf-text czf-gold"));
                panel.Add(head);
                VisualElement bar = UiKit.Bar(c.MaxLevel > 0 ? level / (float)c.MaxLevel : 0f, "czf-bar__fill--special");
                bar.style.marginTop = 6; bar.style.marginBottom = 8;
                panel.Add(bar);
                panel.Add(Text(c.Description, "czf-small"));
                string now = Note(c, level - 1), next = Note(c, level);
                if (now != null) panel.Add(MenuKit.Fact("Fitted now", now, "czf-small czf-green"));

                if (cost < 0)
                {
                    panel.Add(MenuKit.IconLine(IconKind.Tick, "Fully upgraded", "czf-small czf-green"));
                    continue;
                }
                if (next != null) panel.Add(MenuKit.Fact("Next level", next, "czf-small czf-cyan"));
                VisualElement buy = El("czf-row--spread");
                buy.Add(MenuKit.Cost(cost, 0));
                string key = "component:" + c.Id;
                Button upgrade = Keyed(Btn("Upgrade", () => Upgrade(c, key), p.Coins >= cost ? "czf-button--primary" : null), key);
                buy.Add(upgrade);
                panel.Add(buy);
                if (i == 0) FirstFocus ??= upgrade;
            }

            // ---- paint schemes ----
            list.Add(Text("Paint schemes", "czf-subheading"));
            list.Add(Text("Purely for looks: paint never changes how an aircraft flies.", "czf-small"));
            VisualElement skins = El("czf-row--wrap");
            skins.style.justifyContent = Justify.FlexStart;
            skins.style.alignItems = Align.Stretch;
            list.Add(skins);
            SkinDef current = MenuKit.SelectedSkin(p, a);
            SkinCard(skins, null, "Factory paint", a.ColourPrimary, a.ColourSecondary, a.ColourGlow, current == null);
            for (int i = 0; i < Content.Skins.Count; i++)
            {
                SkinDef s = Content.Skins[i];
                if (s.AircraftId != a.Id) continue;
                SkinCard(skins, s, s.Name, s.ColourPrimary, s.ColourSecondary, s.ColourGlow, current == s);
            }
        }

        private static string Note(ComponentDef c, int index) =>
            c.LevelNotes != null && index >= 0 && index < c.LevelNotes.Length ? c.LevelNotes[index] : null;

        private void Upgrade(ComponentDef c, string key)
        {
            Profile p = Profile;
            int cost = Hangar.ComponentCost(p, Aircraft.Id, c.Kind);
            PurchaseResult r = Hangar.UpgradeComponent(p, Aircraft.Id, c.Kind);
            int level = p.ComponentLevels(Aircraft.Id)[(int)c.Kind];
            if (MenuKit.Report(Ui, p, r, c.Name + " upgraded to level " + level + ".", "You need to own the " + Aircraft.Name + " before you can upgrade it.", cost, 0)) Changed(key);
        }

        private void SkinCard(VisualElement row, SkinDef skin, string name, uint primary, uint secondary, uint glow, bool inUse)
        {
            Profile p = Profile;
            bool owned = skin == null || p.OwnedSkins.Contains(skin.Id);
            VisualElement card = El("czf-card" + (inUse ? " czf-card--selected" : ""));
            card.style.width = Wide ? Length.Percent(31) : Length.Percent(47);
            card.style.minWidth = 0;
            card.Add(Text(name, "czf-card__title"));
            VisualElement swatches = El("czf-row");
            swatches.style.marginTop = 6; swatches.style.marginBottom = 6;
            swatches.Add(MenuKit.Swatch(primary)); swatches.Add(MenuKit.Swatch(secondary)); swatches.Add(MenuKit.Swatch(glow));
            card.Add(swatches);

            string key = "skin:" + (skin != null ? skin.Id : "factory");
            if (inUse) card.Add(MenuKit.IconLine(IconKind.Tick, "In use", "czf-small czf-green"));
            else if (owned) card.Add(Keyed(Btn("Use", () => Use(skin, name, key), "czf-button--small"), key));
            else
            {
                card.Add(MenuKit.Cost(skin.CostCoins, skin.CostCrystals));
                bool affordable = p.Coins >= skin.CostCoins && p.Crystals >= skin.CostCrystals;
                card.Add(Keyed(Btn("Buy", () => BuySkin(skin, key), affordable ? "czf-button--small czf-button--primary" : "czf-button--small"), key));
            }

            // Looking at a paint scheme (focus or pointer) previews it on the stage; looking away shows the one in use again.
            card.RegisterCallback<FocusInEvent>(_ => Ui.Stage?.ShowAircraft(Aircraft, Pilot, skin));
            card.RegisterCallback<FocusOutEvent>(_ => ShowAircraft());
            card.RegisterCallback<PointerEnterEvent>(_ => Ui.Stage?.ShowAircraft(Aircraft, Pilot, skin));
            card.RegisterCallback<PointerLeaveEvent>(_ => ShowAircraft());
            row.Add(card);
        }

        private void Use(SkinDef skin, string name, string key)
        {
            if (!Hangar.SelectSkin(Profile, Aircraft.Id, skin != null ? skin.Id : null))
            {
                Ui.Notify("That paint scheme is not in your collection yet.", true);
                return;
            }
            Ui.Notify(name + " applied.");
            Changed(key);
        }

        private void BuySkin(SkinDef skin, string key)
        {
            Profile p = Profile;
            PurchaseResult r = Hangar.BuySkin(p, skin.Id);
            if (!MenuKit.Report(Ui, p, r, skin.Name + " is yours, and freshly painted on!", "You need to own the " + Aircraft.Name + " first.", skin.CostCoins, skin.CostCrystals)) return;
            Hangar.SelectSkin(p, Aircraft.Id, skin.Id);
            Changed(key);
        }
    }

    /// <summary>Primary weapon family, a preview of its in-mission upgrades, the default secondary weapon and beam finishes.</summary>
    public sealed class WeaponsScreen : LoadoutScreen
    {
        private string _previewId;
        private VisualElement _path;

        protected override string Title => "Weapons";

        protected override void Fill(VisualElement list)
        {
            Profile p = Profile;
            AircraftDef a = Aircraft;
            string mountedId = Hangar.PrimaryFor(p, a.Id);
            if (_previewId == null || !Hangar.CanMount(a, _previewId)) _previewId = mountedId;

            // ---- primary ----
            list.Add(Text("Primary weapon", "czf-subheading"));
            list.Add(Text("The " + a.Name + " can mount these weapon families. Switching is free, so try them all.", "czf-small"));
            VisualElement primaries = El(Wide ? "czf-row" : "czf-col");
            primaries.style.alignItems = Align.Stretch;
            list.Add(primaries);
            PrimaryCard(primaries, a.PrimaryWeaponId, mountedId, true);
            for (int i = 0; a.AltPrimaryIds != null && i < a.AltPrimaryIds.Length; i++)
                if (a.AltPrimaryIds[i] != a.PrimaryWeaponId) PrimaryCard(primaries, a.AltPrimaryIds[i], mountedId, false);

            // ---- upgrade path of the highlighted family ----
            _path = El("czf-panel czf-panel--soft");
            list.Add(_path);
            FillPath();

            // ---- secondary ----
            WeaponDef secondary = Content.Weapon(a.DefaultSecondaryId);
            if (secondary != null)
            {
                VisualElement panel = Section(list, "Secondary weapon", "czf-panel czf-panel--soft");
                panel.Add(Text(secondary.Name, "czf-card__title"));
                panel.Add(Text(secondary.Description, "czf-small"));
                AddTraits(panel, secondary);
                panel.Add(Text("Fitted as standard. More secondary weapons can be picked up as upgrades during a mission.", "czf-small"));
            }

            // ---- beam finishes ----
            list.Add(Text("Beam finish", "czf-subheading"));
            list.Add(Text("A cosmetic tint for every beam weapon you fire. Bought with Zen Crystals.", "czf-small"));
            VisualElement finishes = El("czf-row--wrap");
            finishes.style.justifyContent = Justify.FlexStart;
            finishes.style.alignItems = Align.Stretch;
            list.Add(finishes);
            for (int i = 0; i < Content.BeamSkins.Count; i++) FinishCard(finishes, Content.BeamSkins[i]);
        }

        private void PrimaryCard(VisualElement row, string weaponId, string mountedId, bool standard)
        {
            WeaponDef w = Content.Weapon(weaponId);
            if (w == null || !Hangar.CanMount(Aircraft, weaponId)) return;
            bool mounted = weaponId == mountedId;
            string key = "primary:" + weaponId;
            VisualElement card = UiKit.Card(Ui, w.Name, standard ? "Standard fit" : "Alternative", w.Description, () => Mount(w, key), mounted ? "czf-card--selected" : null);
            card.style.minWidth = 0;
            if (Wide) { card.style.flexGrow = 1; card.style.flexBasis = 0; }
            AddTraits(card, w);
            card.Add(mounted ? MenuKit.IconLine(IconKind.Tick, "Mounted", "czf-small czf-green") : MenuKit.IconLine(IconKind.Bolt, "Press to mount", "czf-small czf-muted"));
            card.RegisterCallback<FocusInEvent>(_ => Preview(weaponId));
            card.RegisterCallback<PointerEnterEvent>(_ => Preview(weaponId));
            Keyed(card, key);
            if (mounted) FirstFocus ??= card;
            row.Add(card);
        }

        /// <summary>Element chips, plus a "Premium beam" chip for the beam families.</summary>
        private static void AddTraits(VisualElement parent, WeaponDef w)
        {
            VisualElement chips = El("czf-row");
            chips.style.flexWrap = Wrap.Wrap;
            chips.pickingMode = PickingMode.Ignore;
            if (w.IsBeam) chips.Add(UiKit.Chip("Premium beam", "czf-chip--gold"));
            string elements = MenuKit.ElementNames(w.Elements, "  ·  ");
            if (elements.Length > 0) chips.Add(UiKit.Chip(elements, "czf-chip--crystal"));
            if (chips.childCount > 0) parent.Add(chips);
        }

        private void Mount(WeaponDef w, string key)
        {
            if (Hangar.PrimaryFor(Profile, Aircraft.Id) == w.Id) { Ui.Notify(w.Name + " is already mounted."); return; }
            if (!Hangar.SelectPrimary(Profile, Aircraft.Id, w.Id))
            {
                Ui.Notify("The " + Aircraft.Name + " cannot mount the " + w.Name + ".", true);
                return;
            }
            _previewId = w.Id;
            Ui.Notify(w.Name + " mounted on the " + Aircraft.Name + ".");
            Changed(key);
        }

        private void Preview(string weaponId)
        {
            if (_previewId == weaponId || _path == null) return;
            _previewId = weaponId;
            FillPath();
        }

        /// <summary>The upgrades this weapon family can receive during a mission (read-only preview).</summary>
        private void FillPath()
        {
            _path.Clear();
            WeaponDef w = Content.Weapon(_previewId);
            if (w == null) return;
            _path.Add(Text(w.Name + ": upgrades during a mission", "czf-subheading"));
            _path.Add(Text("Each level-up offers a few of these at random. You cannot buy them here; this is just a peek at what to look out for.", "czf-small"));
            UpgradeDef evolution = null;
            for (int i = 0; i < Content.Upgrades.Count; i++)
            {
                UpgradeDef u = Content.Upgrades[i];
                if (u.WeaponId != w.Id) continue;
                if (u.Category == UpgradeCategory.Evolution) { evolution = u; continue; }
                if (u.Category != UpgradeCategory.Primary) continue;
                VisualElement row = El("czf-setting");
                VisualElement text = El("czf-col");
                text.style.flexShrink = 1; text.style.flexGrow = 1;
                text.Add(Text(u.Name, "czf-text"));
                text.Add(Text(u.Description, "czf-small"));
                row.Add(text);
                VisualElement chips = El("czf-col");
                chips.style.alignItems = Align.FlexEnd; chips.style.flexShrink = 0;
                chips.Add(UiKit.Chip(UpgradeScreen.RarityName(u.Rarity), u.Rarity == Rarity.Common ? null : "czf-chip--gold"));
                if (u.MaxStacks > 1) chips.Add(UiKit.Chip("Up to level " + u.MaxStacks));
                row.Add(chips);
                _path.Add(row);
            }
            if (evolution == null) return;
            // Evolutions are part of the collection: keep the surprise until the player has found one.
            if (Profile.Evolutions.Contains(w.Id))
            {
                _path.Add(MenuKit.IconLine(IconKind.Star, "Evolution: " + evolution.Name, "czf-text czf-gold"));
                _path.Add(Text(evolution.Description, "czf-small"));
            }
            else _path.Add(MenuKit.IconLine(IconKind.StarEmpty, SynergyCollectionScreen.EvolutionHint(evolution, w)));
        }

        private void FinishCard(VisualElement row, BeamSkinDef s)
        {
            Profile p = Profile;
            bool owned = p.OwnedBeamSkins.Contains(s.Id), inUse = p.SelectedBeamSkin == s.Id;
            VisualElement card = El("czf-card" + (inUse ? " czf-card--selected" : ""));
            card.style.width = Wide ? Length.Percent(47) : Length.Percent(96);
            card.style.minWidth = 0;
            card.Add(Text(s.Name, "czf-card__title"));
            card.Add(Text(s.Description, "czf-card__body"));
            string key = "finish:" + s.Id;
            if (inUse) card.Add(MenuKit.IconLine(IconKind.Tick, "In use", "czf-small czf-green"));
            else if (owned) card.Add(Keyed(Btn("Use", () => UseFinish(s, key), "czf-button--small"), key));
            else
            {
                card.Add(MenuKit.Cost(0, s.CostCrystals));
                card.Add(Keyed(Btn("Buy", () => BuyFinish(s, key), p.Crystals >= s.CostCrystals ? "czf-button--small czf-button--primary" : "czf-button--small"), key));
            }
            row.Add(card);
        }

        private void UseFinish(BeamSkinDef s, string key)
        {
            if (!Hangar.SelectBeamSkin(Profile, s.Id))
            {
                Ui.Notify("That beam finish is not in your collection yet.", true);
                return;
            }
            Ui.Notify(s.Name + " beam finish selected.");
            Changed(key);
        }

        private void BuyFinish(BeamSkinDef s, string key)
        {
            Profile p = Profile;
            PurchaseResult r = Hangar.BuyBeamSkin(p, s.Id);
            if (!MenuKit.Report(Ui, p, r, s.Name + " beam finish unlocked and selected!", null, 0, s.CostCrystals)) return;
            Hangar.SelectBeamSkin(p, s.Id);
            Changed(key);
        }
    }
}
