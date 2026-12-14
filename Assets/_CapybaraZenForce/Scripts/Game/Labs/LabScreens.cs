using System;
using CapybaraZenForce.Sim;
using UnityEngine;
using UnityEngine.UIElements;

namespace CapybaraZenForce.Game
{
    public static partial class UiScreens
    {
        static partial void RegisterLabs(UiRoot ui)
        {
            ui.Register("beamlab", () => new BeamLabScreen());
            ui.Register("stress", () => new StressScreen());
        }
    }

    /// <summary>Shared layout of the two laboratory screens: a control panel that leaves the playfield visible and can be hidden.</summary>
    public abstract class LabScreen : UiScreen
    {
        protected VisualElement Panel, Controls;
        protected Label Readout;
        private Button _hide;
        private bool _hidden;

        public override bool RebuildsOnOrientationChange => true;

        protected void BuildShell(string title)
        {
            _hidden = false;
            Root.RemoveFromClassList("czf-screen");
            Root.style.flexGrow = 1;
            Root.pickingMode = PickingMode.Ignore;
            bool wide = Ui.Landscape;

            Panel = El("czf-panel");
            Panel.style.position = Position.Absolute;
            if (wide) { Panel.style.left = 12; Panel.style.top = 12; Panel.style.bottom = 12; Panel.style.width = Length.Percent(31); }
            else { Panel.style.left = 12; Panel.style.right = 12; Panel.style.bottom = 12; Panel.style.height = Length.Percent(44); }
            Root.Add(Panel);

            VisualElement head = El("czf-row czf-row--spread");
            head.Add(Text(title, "czf-subheading"));
            _hide = Btn("Hide", ToggleHidden, "czf-button--small czf-button--ghost");
            head.Add(_hide);
            Panel.Add(head);

            Readout = Text("", "czf-small czf-cyan");
            Readout.style.whiteSpace = WhiteSpace.Normal;
            Panel.Add(Readout);

            ScrollView sv = new ScrollView(ScrollViewMode.Vertical);
            sv.AddToClassList("czf-scroll");
            Panel.Add(sv);
            Controls = sv.contentContainer;

            VisualElement foot = El("czf-row--wrap");
            Panel.Add(foot);
            BuildFooter(foot);
            Button back = Btn("Back to menu", () => App.GoToMenu("main"), "czf-button--small czf-button--ghost");
            foot.Add(back);
            FirstFocus = _hide;
        }

        protected virtual void BuildFooter(VisualElement foot) { }

        private void ToggleHidden()
        {
            _hidden = !_hidden;
            _hide.text = _hidden ? "Show controls" : "Hide";
            for (int i = 1; i < Panel.childCount; i++) Panel[i].style.display = _hidden ? DisplayStyle.None : DisplayStyle.Flex;
            if (Ui.Landscape) { Panel.style.bottom = _hidden ? StyleKeyword.Auto : 12; }
            else { Panel.style.height = _hidden ? StyleKeyword.Auto : Length.Percent(44); }
        }

        protected VisualElement Slider(string label, float value, float min, float max, Action<float> changed, string unit = "")
        {
            VisualElement row = UiKit.SliderRow(Ui, label, value, min, max, changed, v => v.ToString(max - min >= 20f ? "0" : "0.00") + unit);
            Controls.Add(row);
            return row;
        }

        protected VisualElement IntSlider(string label, int value, int min, int max, Action<int> changed)
        {
            VisualElement row = UiKit.SliderRow(Ui, label, value, min, max, v => changed(Mathf.RoundToInt(v)), v => Mathf.RoundToInt(v).ToString());
            Controls.Add(row);
            return row;
        }

        protected void Toggle(string label, bool value, Action<bool> changed) => Controls.Add(UiKit.Toggle(Ui, label, value, changed));
        protected void Choice(string label, string[] options, int index, Action<int> changed) => Controls.Add(UiKit.Choice(Ui, label, options, index, changed));

        public override bool OnBack() { App.GoToMenu("main"); return true; }
    }

    /// <summary>Controls of the Beam Laboratory (every item the specification lists, all live).</summary>
    public sealed class BeamLabScreen : LabScreen
    {
        private static readonly string[] Stages = { "Charge", "Release", "Expansion", "Sustain", "Dissipation" };
        private static readonly string[] Qualities = { "Low", "Medium", "High" };

        public override void Build()
        {
            BeamLabController lab = BeamLabController.Current;
            BuildShell("Beam Laboratory");
            if (lab == null) { Controls.Add(Text("The laboratory is only available in the BeamLab scene.", "czf-small")); return; }

            Choice("Beam", BeamLabController.BeamNames, lab.Beam, i => lab.Beam = i);
            IntSlider("Level", lab.Level, 1, 7, v => lab.Level = v);
            Toggle("Evolved form", lab.Evolved, v => lab.Evolved = v);
            Slider("Length", lab.Length, 2f, 15f, v => lab.Length = v);
            Slider("Width", lab.Width, 0.2f, 1.4f, v => lab.Width = v);
            Slider("Core intensity", lab.CoreIntensity, 0f, 2.5f, v => lab.CoreIntensity = v);
            Slider("Halo intensity", lab.HaloIntensity, 0f, 2.5f, v => lab.HaloIntensity = v);
            Slider("Particle density", lab.ParticleDensity, 0f, 2f, v => lab.ParticleDensity = v);
            Slider("Flow speed", lab.FlowSpeed, 0f, 3f, v => lab.FlowSpeed = v);
            Slider("Noise frequency", lab.NoiseFrequency, 0.25f, 3f, v => lab.NoiseFrequency = v);
            Slider("Circle rotation speed", lab.CircleSpin, -3f, 3f, v => lab.CircleSpin = v);
            Slider("Charge duration", lab.ChargeDuration, 0.1f, 2.5f, v => lab.ChargeDuration = v, " s");
            Slider("Impact intensity", lab.ImpactIntensity, 0f, 2.5f, v => lab.ImpactIntensity = v);
            Slider(PostFx.Available ? "Bloom" : "Bloom (no post-processing backend)", lab.Bloom, 0f, 2.5f, v => lab.Bloom = v);
            Slider("Background brightness", lab.BackgroundBrightness, 0f, 2f, v => lab.BackgroundBrightness = v);
            Slider("Camera angle", lab.CameraAngle, 0f, 55f, v => lab.CameraAngle = v, "°");
            Choice("Quality level", Qualities, (int)RenderKit.Quality, i => lab.SetQuality(i));
            IntSlider("Simultaneous beams", lab.Count, 1, 8, v => lab.Count = v);
            Toggle("Different beam in every lane", lab.AllTypes, v => lab.AllTypes = v);
            Toggle("Training target (impact)", lab.Target, v => lab.Target = v);
            Toggle("Loop the whole life cycle", lab.Looping, v => lab.Looping = v);
            Choice("Hold stage (loop off)", Stages, Mathf.Clamp((int)lab.HoldStage - 1, 0, 4), i => lab.HoldStage = (BeamStage)(i + 1));
            Slider("Sustain time", lab.SustainSeconds, 0.5f, 8f, v => lab.SustainSeconds = v, " s");
            if (Content.BeamSkins.Count > 1)
            {
                string[] skins = new string[Content.BeamSkins.Count];
                for (int i = 0; i < skins.Length; i++) skins[i] = Content.BeamSkins[i].Name;
                Choice("Beam skin", skins, lab.HueSkin, i => lab.HueSkin = i);
            }
        }

        protected override void BuildFooter(VisualElement foot)
        {
            foot.Add(Btn("Fire", () => BeamLabController.Current?.Fire(), "czf-button--small czf-button--primary"));
        }

        public override void Tick(float dt)
        {
            BeamLabController lab = BeamLabController.Current;
            if (lab == null || Readout == null) return;
            Readout.text = BeamLabController.BeamNames[Mathf.Clamp(lab.Beam, 0, 7)] + "  ·  " + StageName(lab.Stage) + " " + lab.StageTime.ToString("0.0") + " s  ·  beams " + lab.BeamsDrawn
                + "  ·  quads " + lab.Quads + "  ·  particles " + lab.ParticlesAlive + "  ·  " + lab.FrameMs.ToString("0.0") + " ms";
        }

        private static string StageName(BeamStage s)
        {
            switch (s)
            {
                case BeamStage.Charge: return "Charge"; case BeamStage.Release: return "Release"; case BeamStage.Expansion: return "Expansion";
                case BeamStage.Sustain: return "Sustain"; case BeamStage.Dissipate: return "Dissipation"; default: return "Idle";
            }
        }
    }

    /// <summary>Controls and live measurements of the combat stress test.</summary>
    public sealed class StressScreen : LabScreen
    {
        private static readonly string[] Qualities = { "Low", "Medium", "High" };
        private Label _numbers;
        private float _refresh;

        public override void Build()
        {
            StressTestController test = StressTestController.Current;
            BuildShell("Combat stress test");
            if (test == null) { Controls.Add(Text("The stress test is only available in the CombatStressTest scene.", "czf-small")); return; }

            _numbers = Text("", "czf-small");
            _numbers.style.whiteSpace = WhiteSpace.Normal;
            Controls.Add(_numbers);
            IntSlider("Hostile projectiles", test.TargetBullets, 500, 6000, v => test.TargetBullets = v / 100 * 100);
            IntSlider("Enemies", test.TargetEnemies, 10, 200, v => test.TargetEnemies = v / 10 * 10);
            IntSlider("Decorative particles", test.TargetParticles, 0, 14000, v => test.TargetParticles = v / 500 * 500);
            Controls.Add(Btn("Apply projectile and enemy targets (restarts)", () => test.Restart(), "czf-button--small"));
            Toggle("Autopilot flies", test.AutoPilotOn, v => test.AutoPilotOn = v);
            Toggle("Player weapons firing", test.Firing, v => test.Firing = v);
            Choice("Quality level", Qualities, (int)RenderKit.Quality, i => { RenderKit.ApplyQuality((QualityTier)i); PostFx.Apply(Camera.main); });
            Controls.Add(Text("All figures are measured on this device while the scene runs. Use a development or release player build for meaningful numbers; the Editor adds overhead.", "czf-small czf-muted"));
        }

        protected override void BuildFooter(VisualElement foot)
        {
            foot.Add(Btn("Log report", () =>
            {
                StressTestController test = StressTestController.Current;
                if (test == null) return;
                Debug.Log(test.Report());
                Ui.Notify("Report written to the log");
            }, "czf-button--small czf-button--primary"));
        }

        public override void Tick(float dt)
        {
            StressTestController test = StressTestController.Current;
            if (test == null || Readout == null) return;
            _refresh -= dt;
            if (_refresh > 0f) return;
            _refresh = 0.25f;
            Readout.text = test.FpsAverage.ToString("0.0") + " fps  ·  " + test.FrameMsAverage.ToString("0.00") + " ms average  ·  " + test.FrameMsP99.ToString("0.00") + " ms 99th  ·  " + test.FrameMsWorst.ToString("0.00") + " ms worst";
            if (_numbers != null)
                _numbers.text = "Projectiles " + test.Bullets + "  ·  enemies " + test.Enemies + "  ·  player shots " + test.Shots + "  ·  particles " + test.Particles
                    + "\nSimulation " + test.SimMsPerStep.ToString("0.000") + " ms per step (worst " + test.SimMsWorst.ToString("0.000") + ")  ·  batch building " + test.RenderSubmitMs.ToString("0.00") + " ms"
                    + "\nModel draw calls " + test.ActorDrawCalls + "  ·  dropped quads " + test.DroppedQuads
                    + "\nManaged heap growth " + test.ManagedBytesPerFrame + " bytes per frame  ·  generation-0 collections " + test.Gen0Collections;
        }
    }
}
