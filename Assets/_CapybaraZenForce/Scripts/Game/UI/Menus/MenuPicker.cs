using System.Collections.Generic;
using CapybaraZenForce.Sim;
using UnityEngine;
using UnityEngine.UIElements;

namespace CapybaraZenForce.Game
{
    /// <summary>
    /// Shared layout of the "pick one and look at it" screens (aircraft, pilots, boss collection): a list of
    /// cards, the highlighted item on the 3D stage, and a detail panel with its actions. Moving the focus over
    /// the cards previews each item; pressing a card moves on to its action button. Portrait stacks stage, a
    /// horizontal strip of cards and the details; landscape puts the list left, the stage in the middle and
    /// the details on the right.
    /// </summary>
    public abstract class PickerScreen : MenuScreen
    {
        /// <summary>Index of the item being previewed.</summary>
        protected int Highlight = -1;
        /// <summary>The detail panel's main button (set by <see cref="FillDetail"/>); pressing a card focuses it.</summary>
        protected Focusable ActionFocus;

        private readonly List<VisualElement> _cards = new List<VisualElement>(32);
        private VisualElement _detailBody, _detailActions;
        private ScrollView _picker, _detailScroll;
        private bool _focusAction;

        protected abstract string Title { get; }
        protected virtual string Note => null;
        protected abstract int Count { get; }
        protected abstract int InitialHighlight();
        /// <summary>Adds one card per item with <see cref="AddCard"/> (optionally inside <see cref="Group"/>s).</summary>
        protected abstract void FillPicker(VisualElement content, bool horizontal);
        protected abstract void FillDetail(VisualElement body, VisualElement actions, int index);
        /// <summary>Shows the item on the 3D stage.</summary>
        protected abstract void Present(int index);
        protected virtual void FillFooter(VisualElement footer) { }

        protected sealed override void BuildMenu()
        {
            int count = Count;
            _cards.Clear();
            for (int i = 0; i < count; i++) _cards.Add(null);
            ActionFocus = null;
            if (Highlight < 0 || Highlight >= count) Highlight = Mathf.Clamp(InitialHighlight(), 0, Mathf.Max(0, count - 1));

            WidePadding();
            Header(Title, true, Note);

            VisualElement window = MenuKit.StageWindow(Ui);
            MenuKit.MakeTurnable(Ui, window);

            bool horizontal = !Wide;
            _picker = new ScrollView(horizontal ? ScrollViewMode.Horizontal : ScrollViewMode.Vertical);
            _picker.style.flexGrow = 0; _picker.style.flexShrink = 0;

            VisualElement detail = El("czf-panel");
            _detailScroll = new ScrollView(ScrollViewMode.Vertical);
            _detailScroll.AddToClassList("czf-scroll");
            _detailScroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            detail.Add(_detailScroll);
            _detailBody = _detailScroll.contentContainer;
            _detailActions = El("czf-row--wrap");
            _detailActions.style.alignItems = Align.Center;
            _detailActions.style.flexShrink = 0;
            detail.Add(_detailActions);

            if (Wide)
            {
                VisualElement row = El("czf-row czf-grow");
                row.style.alignItems = Align.Stretch;
                _picker.style.width = 350;
                _picker.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
                window.style.flexGrow = 1; window.style.flexBasis = 0; window.style.minHeight = 0;
                detail.style.width = Length.Percent(40); detail.style.flexShrink = 0;
                row.Add(_picker); row.Add(window); row.Add(detail);
                Root.Add(row);
            }
            else
            {
                window.style.flexGrow = 0; window.style.flexShrink = 0;
                window.style.flexBasis = Length.Percent(27); window.style.minHeight = 300;
                _picker.verticalScrollerVisibility = ScrollerVisibility.Hidden;
                detail.style.flexGrow = 1; detail.style.flexBasis = 0;
                Root.Add(window); Root.Add(_picker); Root.Add(detail);
            }

            FillPicker(_picker.contentContainer, horizontal);
            VisualElement footer = Footer();
            BackButton(footer);
            FillFooter(footer);

            if (count > 0)
            {
                Mark();
                ShowDetail();
            }
            VisualElement current = Card(Highlight);
            FirstFocus = _focusAction && ActionFocus != null ? ActionFocus : current;
            _focusAction = false;
            MenuKit.KeepInView(_picker, current);
        }

        private VisualElement Card(int index) => index >= 0 && index < _cards.Count ? _cards[index] : null;

        /// <summary>A labelled group of cards inside the picker (boss collection: one group per world).</summary>
        protected VisualElement Group(VisualElement content, string label, bool horizontal)
        {
            VisualElement group = El("czf-col");
            group.style.flexShrink = 0;
            Label l = Text(label, "czf-small czf-gold");
            l.style.marginLeft = 12; l.style.marginTop = 4;
            l.style.whiteSpace = WhiteSpace.NoWrap;
            group.Add(l);
            VisualElement cards = El(horizontal ? "czf-row" : "czf-col");
            cards.style.alignItems = Align.Stretch;
            group.Add(cards);
            content.Add(group);
            return cards;
        }

        /// <summary>Adds the card of item <paramref name="index"/>; <paramref name="state"/> is a short status line under the title.</summary>
        protected VisualElement AddCard(VisualElement parent, int index, string title, string tag, VisualElement state, bool locked, bool horizontal)
        {
            VisualElement card = UiKit.Card(Ui, title, tag, null, () => Pick(index), locked ? "czf-card--locked" : null);
            card.style.flexShrink = 0;
            card.style.minHeight = 104;
            if (horizontal) { card.style.width = 280; card.style.minWidth = 0; }
            else card.style.minWidth = 0;
            if (state != null) card.Add(state);
            card.RegisterCallback<FocusInEvent>(_ => SetHighlight(index));
            if (index >= 0 && index < _cards.Count) _cards[index] = card;
            parent.Add(card);
            return card;
        }

        private void Pick(int index)
        {
            SetHighlight(index);
            ActionFocus?.Focus();
        }

        private void SetHighlight(int index)
        {
            if (index == Highlight || index < 0 || index >= Count) return;
            Highlight = index;
            Mark();
            ShowDetail();
        }

        private void Mark()
        {
            for (int i = 0; i < _cards.Count; i++) _cards[i]?.EnableInClassList("czf-card--selected", i == Highlight);
        }

        /// <summary>Rebuilds the detail panel and the stage for the highlighted item (the list keeps its focus and position).</summary>
        protected void ShowDetail()
        {
            _detailBody.Clear();
            _detailActions.Clear();
            ActionFocus = null;
            _detailScroll.scrollOffset = Vector2.zero;
            FillDetail(_detailBody, _detailActions, Highlight);
            Present(Highlight);
        }

        /// <summary>Something was bought or selected: save, rebuild, and put the focus on the item's action button.</summary>
        protected void Applied()
        {
            _focusAction = true;
            App.Save();
            Refresh();
        }
    }
}
