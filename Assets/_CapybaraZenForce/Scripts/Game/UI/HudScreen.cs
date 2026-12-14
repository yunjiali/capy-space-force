using System.Collections.Generic;
using CapybaraZenForce.Sim;
using UnityEngine;
using UnityEngine.UIElements;

namespace CapybaraZenForce.Game
{
    /// <summary>
    /// The in-mission HUD: hearts and shields (icons, not just colour), level and experience, score and combo,
    /// the Zen meter, Special cooldown, boss health, mission progress, banners, short messages and screen flashes.
    /// The HUD stays inside the combat lane on wide displays and its two big buttons work for touch and mouse.
    /// </summary>
    public sealed class HudScreen : UiScreen, IMissionFeedback
    {
        private sealed class PlayerBlock
        {
            public VisualElement Root, Hearts, Shields, XpBar, SpecialBar, ZenBar;
            public Label Level;
            public Button SpecialButton, ZenButton;
            public int LastHp = -1, LastMaxHp = -1, LastShields = -1, LastMaxShields = -1, LastLevel = -1;
            public bool LastZenReady, LastSpecialReady;
        }

        private MissionRunner _run;
        private VisualElement _lane, _bossBox, _bossBar, _bannerBox, _toastBox, _flash, _progress, _objectiveBox;
        private Label _score, _combo, _coins, _bossName, _bannerTitle, _bannerSub, _timer, _perf;
        private readonly PlayerBlock[] _blocks = new PlayerBlock[2];
        private readonly List<Label> _toasts = new List<Label>(6);
        private readonly List<float> _toastTimes = new List<float>(6);
        private long _lastScore = -1; private int _lastCombo = -1, _lastCoins = -1, _lastSecond = -1;
        private float _bannerTime, _bannerLength, _flashValue;
        private Color _flashColour;
        private float _laneCheck;
        private BossDef _lastBoss;

        public override void Build()
        {
            _run = MissionRunner.Current;
            Root.RemoveFromClassList("czf-screen");
            Root.pickingMode = PickingMode.Ignore;
            Ui.Hud = this;

            _flash = El("czf-hud__flash");
            _flash.pickingMode = PickingMode.Ignore;
            _flash.style.opacity = 0f;
            Root.Add(_flash);

            _lane = El("czf-hud__lane czf-hud");
            _lane.pickingMode = PickingMode.Ignore;
            Root.Add(_lane);

            // ---- top: player status, score, pause ----
            VisualElement top = El("czf-hud__top");
            top.pickingMode = PickingMode.Ignore;
            _lane.Add(top);
            int players = _run != null ? _run.Sim.Players.Length : 1;
            _blocks[0] = BuildBlock(0);
            top.Add(_blocks[0].Root);

            VisualElement mid = El("czf-col");
            mid.style.alignItems = Align.Center;
            mid.pickingMode = PickingMode.Ignore;
            _score = Text("0", "czf-hud__score");
            _combo = Text("", "czf-hud__combo");
            _timer = Text("", "czf-small");
            mid.Add(_score); mid.Add(_combo); mid.Add(_timer);
            top.Add(mid);

            VisualElement right = El("czf-col");
            right.style.alignItems = Align.FlexEnd;
            right.pickingMode = PickingMode.Ignore;
            Button pause = Btn("II", () => _run?.Pause(), "czf-button--small czf-button--ghost");
            pause.focusable = false;
            pause.tooltip = "Pause";
            VisualElement coinRow = El("czf-row");
            coinRow.Add(new UiIcon(IconKind.Coin, 34f));
            _coins = Text("0", "czf-hud__combo");
            coinRow.Add(_coins);
            right.Add(pause);
            right.Add(coinRow);
            if (players > 1) { _blocks[1] = BuildBlock(1); right.Add(_blocks[1].Root); }
            top.Add(right);

            _progress = UiKit.Bar(0f, "czf-bar__fill--xp");
            _progress.style.height = 10; _progress.style.marginTop = 8;
            _progress.pickingMode = PickingMode.Ignore;
            _lane.Add(_progress);

            // ---- boss ----
            _bossBox = El("czf-hud__boss");
            _bossBox.pickingMode = PickingMode.Ignore;
            _bossName = Text("", "czf-hud__bossname");
            _bossBar = UiKit.Bar(1f, "czf-bar__fill--boss", "czf-bar--thick");
            _bossBox.Add(_bossName); _bossBox.Add(_bossBar);
            _bossBox.style.display = DisplayStyle.None;
            _lane.Add(_bossBox);

            // ---- messages ----
            _toastBox = El("czf-hud__toasts");
            _toastBox.pickingMode = PickingMode.Ignore;
            _lane.Add(_toastBox);
            _bannerBox = El("czf-hud__banner");
            _bannerBox.pickingMode = PickingMode.Ignore;
            _bannerTitle = Text("", "czf-hud__banner-title");
            _bannerSub = Text("", "czf-hud__banner-sub");
            _bannerBox.Add(_bannerTitle); _bannerBox.Add(_bannerSub);
            _bannerBox.style.display = DisplayStyle.None;
            _lane.Add(_bannerBox);

            // ---- bottom: Special and Zen ----
            VisualElement bottom = El("czf-hud__bottom");
            bottom.pickingMode = PickingMode.Ignore;
            _lane.Add(bottom);
            bool mirrored = Settings.LeftHandedTouch;
            VisualElement p1Buttons = Buttons(0);
            if (players > 1)
            {
                bottom.Add(p1Buttons);
                bottom.Add(Buttons(1));
            }
            else if (mirrored)
            {
                bottom.Add(p1Buttons);
                bottom.Add(El("czf-spacer"));
            }
            else
            {
                bottom.Add(El("czf-spacer"));
                bottom.Add(p1Buttons);
            }

            _perf = Text("", "czf-small");
            _perf.style.position = Position.Absolute; _perf.style.left = 8; _perf.style.bottom = 4;
            _perf.style.display = DisplayStyle.None;
            Root.Add(_perf);

            if (App.Input != null) App.Input.PointerOverUi = Ui.IsPointerOverUi;
            FitLane();
        }

        private PlayerBlock BuildBlock(int player)
        {
            PlayerBlock b = new PlayerBlock();
            b.Root = El("czf-col");
            b.Root.pickingMode = PickingMode.Ignore;
            b.Root.style.minWidth = 300;
            b.Hearts = El("czf-row");
            b.Shields = El("czf-row");
            b.Root.Add(b.Hearts);
            b.Root.Add(b.Shields);
            VisualElement row = El("czf-row");
            b.Level = Text("Lv 1", "czf-small");
            b.Level.style.width = 96;
            b.XpBar = UiKit.Bar(0f, "czf-bar__fill--xp");
            b.XpBar.style.flexGrow = 1;
            row.Add(b.Level); row.Add(b.XpBar);
            b.Root.Add(row);
            return b;
        }

        private VisualElement Buttons(int player)
        {
            PlayerBlock b = _blocks[player] ?? (_blocks[player] = BuildBlock(player));
            VisualElement box = El("czf-row");
            box.style.alignItems = Align.FlexEnd;

            VisualElement specialCol = El("czf-col");
            specialCol.style.alignItems = Align.Center;
            b.SpecialButton = Btn("Special", () => App.Input.PressVirtual(player, true, false), "czf-button--round czf-hud__touch");
            b.SpecialButton.focusable = false;
            b.SpecialBar = UiKit.Bar(0f, "czf-bar__fill--special");
            b.SpecialBar.style.width = 150;
            specialCol.Add(b.SpecialButton); specialCol.Add(b.SpecialBar);

            VisualElement zenCol = El("czf-col");
            zenCol.style.alignItems = Align.Center;
            b.ZenButton = Btn("Zen", () => App.Input.PressVirtual(player, false, true), "czf-button--round czf-hud__touch");
            b.ZenButton.focusable = false;
            b.ZenBar = UiKit.Bar(0f, "czf-bar__fill--zen");
            b.ZenBar.style.width = 150;
            zenCol.Add(b.ZenButton); zenCol.Add(b.ZenBar);

            box.Add(specialCol); box.Add(zenCol);
            return box;
        }

        public override void OnHide()
        {
            if (Ui.Hud == this) Ui.Hud = null;
        }

        public override bool OnBack() => true;      // "back" does nothing on the HUD; pausing has its own button and key

        /// <summary>Keeps the HUD inside the 9 × 16 combat lane (it only differs from the screen on wide displays).</summary>
        private void FitLane()
        {
            if (_run == null || _run.View == null) { _lane.style.left = 0; _lane.style.right = 0; return; }
            float w = Root.resolvedStyle.width;
            if (float.IsNaN(w) || w < 10f) { _lane.style.left = 0; _lane.style.right = 0; return; }
            float l = _run.View.Rig.WorldToViewport(-Field.HalfW, 0f).x, r = _run.View.Rig.WorldToViewport(Field.HalfW, 0f).x;
            _lane.style.left = Mathf.Max(0f, l * w);
            _lane.style.right = Mathf.Max(0f, (1f - r) * w);
        }

        public override void Tick(float dt)
        {
            if (_run == null || _run.Sim == null) return;
            GameSim sim = _run.Sim;
            _laneCheck -= dt;
            if (_laneCheck <= 0f) { _laneCheck = 0.5f; FitLane(); }

            for (int i = 0; i < sim.Players.Length && i < 2; i++) UpdateBlock(_blocks[i], sim.Players[i]);

            long score = 0; int coins = 0;
            for (int i = 0; i < sim.Players.Length; i++) { score += sim.Players[i].Score; coins += sim.Players[i].CoinsCollected; }
            if (score != _lastScore) { _lastScore = score; _score.text = UiKit.Number(score); }
            if (coins != _lastCoins) { _lastCoins = coins; _coins.text = coins.ToString(); }
            if (sim.Combo != _lastCombo)
            {
                _lastCombo = sim.Combo;
                _combo.text = sim.Combo >= 5 ? sim.Combo + " combo  x" + sim.ComboMultiplier.ToString("0.0") : "";
            }
            int second = Mathf.FloorToInt(sim.Time);
            if (second != _lastSecond)
            {
                _lastSecond = second;
                _timer.text = sim.Config.Mode == GameMode.Campaign ? "" : UiKit.Clock(sim.Time) + (sim.Config.Mode == GameMode.Survival ? "   Wave " + (sim.Director.Segment + 1) : "");
            }
            UiKit.SetBar(_progress, sim.Director.Progress);

            // boss
            Boss boss = sim.Bosses.Count > 0 ? sim.Bosses[0] : null;
            if (boss != null)
            {
                if (_lastBoss != boss.Def) { _lastBoss = boss.Def; _bossName.text = boss.Def.Name; _bossBox.style.display = DisplayStyle.Flex; }
                UiKit.SetBar(_bossBar, boss.HealthFraction);
            }
            else if (_lastBoss != null) { _lastBoss = null; _bossBox.style.display = DisplayStyle.None; }

            // banner
            if (_bannerTime > 0f)
            {
                _bannerTime -= dt;
                float t = _bannerLength - _bannerTime;
                float a = Mathf.Clamp01(t * 5f) * Mathf.Clamp01(_bannerTime * 3f);
                _bannerBox.style.opacity = a;
                float s = 1f + 0.25f * Mathf.Clamp01(1f - t * 4f);
                _bannerBox.style.scale = new Scale(new Vector3(s, s, 1f));
                if (_bannerTime <= 0f) _bannerBox.style.display = DisplayStyle.None;
            }
            // toasts
            for (int i = _toasts.Count - 1; i >= 0; i--)
            {
                _toastTimes[i] -= dt;
                _toasts[i].style.opacity = Mathf.Clamp01(_toastTimes[i] * 2.5f);
                if (_toastTimes[i] <= 0f) { _toasts[i].RemoveFromHierarchy(); _toasts.RemoveAt(i); _toastTimes.RemoveAt(i); }
            }
            // flash
            if (_flashValue > 0f)
            {
                _flashValue = Mathf.Max(0f, _flashValue - dt * 2.8f);
                _flash.style.backgroundColor = new Color(_flashColour.r, _flashColour.g, _flashColour.b, _flashValue);
                _flash.style.opacity = 1f;
            }
        }

        private void UpdateBlock(PlayerBlock b, Player p)
        {
            if (b == null) return;
            if (p.Hp != b.LastHp || p.MaxHp != b.LastMaxHp)
            {
                b.LastHp = p.Hp; b.LastMaxHp = p.MaxHp;
                Pips(b.Hearts, p.Hp, p.MaxHp, IconKind.Heart, IconKind.HeartEmpty);
            }
            if (p.Shields != b.LastShields || p.MaxShields != b.LastMaxShields)
            {
                b.LastShields = p.Shields; b.LastMaxShields = p.MaxShields;
                Pips(b.Shields, p.Shields, p.MaxShields, IconKind.Shield, IconKind.ShieldEmpty);
            }
            if (p.Level != b.LastLevel) { b.LastLevel = p.Level; b.Level.text = "Lv " + p.Level; }
            UiKit.SetBar(b.XpBar, p.XpToNext > 0f ? p.Xp / p.XpToNext : 0f);
            if (b.ZenBar != null)
            {
                float zen = p.ZenActive ? Mathf.Clamp01(p.ZenTime / Mathf.Max(0.1f, p.ZenDuration)) : Mathf.Clamp01(p.Zen / 100f);
                UiKit.SetBar(b.ZenBar, zen);
                bool ready = p.Zen >= 100f && !p.ZenActive;
                if (ready != b.LastZenReady) { b.LastZenReady = ready; b.ZenButton.EnableInClassList("czf-hud__touch--ready", ready); }
            }
            if (b.SpecialBar != null)
            {
                float cd = p.SpecialCooldownMax > 0f ? 1f - Mathf.Clamp01(p.SpecialCooldown / p.SpecialCooldownMax) : 1f;
                UiKit.SetBar(b.SpecialBar, cd);
                bool ready = p.SpecialCooldown <= 0f && p.SpecialActive <= 0f;
                if (ready != b.LastSpecialReady) { b.LastSpecialReady = ready; b.SpecialButton.EnableInClassList("czf-hud__touch--ready", ready); }
            }
        }

        private static void Pips(VisualElement row, int value, int max, IconKind full, IconKind empty)
        {
            max = Mathf.Clamp(max, 0, 12);
            while (row.childCount > max) row.RemoveAt(row.childCount - 1);
            while (row.childCount < max) { UiIcon icon = new UiIcon(empty, 40f); icon.AddToClassList("czf-pip"); row.Add(icon); }
            for (int i = 0; i < max; i++) ((UiIcon)row[i]).Kind = i < value ? full : empty;
        }

        // ---- IMissionFeedback ------------------------------------------------------------------------------------------
        public void Banner(string title, string subtitle, float seconds, int style)
        {
            _bannerTitle.text = title ?? "";
            _bannerSub.text = subtitle ?? "";
            Color c = style == 1 ? new Color(1f, 0.36f, 0.43f) : (style == 2 ? new Color(1f, 0.82f, 0.33f) : new Color(1f, 0.96f, 0.87f));
            _bannerTitle.style.color = c;
            _bannerBox.style.display = DisplayStyle.Flex;
            _bannerLength = _bannerTime = Mathf.Max(0.8f, seconds);
        }

        public void Toast(string text, int style)
        {
            if (string.IsNullOrEmpty(text)) return;
            if (_toasts.Count >= 3) { _toasts[0].RemoveFromHierarchy(); _toasts.RemoveAt(0); _toastTimes.RemoveAt(0); }
            Label l = Text(text, "czf-toast" + (style == 1 ? " czf-toast--warn" : (style == 2 ? " czf-toast--good" : "")));
            _toastBox.Add(l);
            _toasts.Add(l);
            _toastTimes.Add(Mathf.Clamp(1.8f + text.Length * 0.045f, 2f, 5f));
        }

        public void ScreenFlash(Color colour, float strength)
        {
            if (strength <= 0.01f) return;
            _flashColour = colour;
            _flashValue = Mathf.Max(_flashValue, Mathf.Clamp01(strength) * 0.6f);
        }

        public void ShowPerformance(string text)
        {
            _perf.style.display = string.IsNullOrEmpty(text) ? DisplayStyle.None : DisplayStyle.Flex;
            _perf.text = text ?? "";
        }
    }
}
