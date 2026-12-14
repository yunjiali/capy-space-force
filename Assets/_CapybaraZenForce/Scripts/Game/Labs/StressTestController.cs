using System.Diagnostics;
using CapybaraZenForce.Sim;
using UnityEngine;

namespace CapybaraZenForce.Game
{
    /// <summary>
    /// The combat stress test: the real simulation and the real renderers pushed to a chosen load (by default
    /// about 3,000 hostile projectiles, 100 enemies and 10,000 decorative particles) with live measurements.
    /// Every figure shown is measured on the device while the scene runs; nothing is estimated.
    /// </summary>
    public sealed class StressTestController : MonoBehaviour
    {
        public static StressTestController Current { get; private set; }

        // ---- load (changing the first two restarts the simulation) ---------------------------------------------------
        public int TargetBullets = 3000;
        public int TargetEnemies = 100;
        public int TargetParticles = 10000;
        public bool AutoPilotOn = true;
        public bool Firing = true;

        // ---- measurements ----------------------------------------------------------------------------------------------
        public float FpsAverage { get; private set; }
        public float FrameMsAverage { get; private set; }
        public float FrameMsWorst { get; private set; }         // worst frame of the last window
        public float FrameMsP99 { get; private set; }           // 99th percentile of the last window
        public float SimMsPerStep { get; private set; }
        public float SimMsWorst { get; private set; }
        public float RenderSubmitMs { get; private set; }       // time spent building the batches on the main thread
        public long ManagedBytesPerFrame { get; private set; }  // managed heap growth per frame, averaged over the window
        public int Gen0Collections { get; private set; }        // since the run started
        public int Bullets => _sim != null ? _sim.Bullets.Count : 0;
        public int Shots => _sim != null ? _sim.Shots.Count : 0;
        public int Enemies => _sim != null ? _sim.Enemies.Count : 0;
        public int Particles => _view != null ? _view.Particles.Count : 0;
        public int ActorDrawCalls => _view != null ? _view.Actors.DrawCalls : 0;
        public int DroppedQuads => _view != null ? _view.Field2D.Bullets.Dropped + _view.Field2D.Shots.Dropped + _view.Field2D.ParticleBatch.Dropped : 0;
        public float Seconds { get; private set; }
        public int WindowFrames => Window;

        private const int Window = 240;
        private readonly float[] _frames = new float[Window];
        private readonly float[] _sorted = new float[Window];
        private int _frameIndex, _frameCount;
        private GameApp _app;
        private GameSim _sim;
        private GameView _view;
        private AutoPilot _pilot;
        private readonly InputFrame[] _inputs = new InputFrame[2];
        private readonly Stopwatch _watch = new Stopwatch();
        private float _accumulator;
        private double _simMsSum; private int _simSteps;
        private long _heapLast, _heapGrowth; private int _heapFrames;
        private int _gen0Start;
        private float _emitCarry;

        public void Initialise(GameApp app)
        {
            Current = this;
            _app = app;
            Restart();
            app.Ui.Show("stress");
        }

        /// <summary>Rebuilds the simulation with the current targets.</summary>
        public void Restart()
        {
            _view?.Dispose();
            SimConfig config = Hangar.BuildConfig(_app.Profile, GameMode.StressTest, Content.Worlds[0].Id, Difficulty.Medium, 12345UL, 1, null,
                new[] { "stress_bullets:" + TargetBullets, "stress_enemies:" + TargetEnemies });
            config.BulletCapacity = Mathf.Max(4096, Mathf.NextPowerOfTwo(TargetBullets + 512));
            _sim = new GameSim(config);
            _pilot = new AutoPilot(99UL, 1f);
            _view = new GameView(CameraRig.FindOrCreate(), config.BulletCapacity, config.ShotCapacity, 14000) { Audio = null };
            _view.Bind(_sim, _app.Settings);
            _view.Particles.Budget = _view.Particles.Capacity;      // the stress test deliberately ignores "reduced particles"
            _app.Input.AssignDevices(1);
            _app.Input.ScreenToWorld = _view.Rig.ScreenToWorld;
            _app.Input.Enabled = true;
            _app.Audio.PlayMusic("survival");
            _frameIndex = 0; _frameCount = 0; _simMsSum = 0; _simSteps = 0; SimMsWorst = 0f; Seconds = 0f;
            _heapLast = System.GC.GetTotalMemory(false); _heapGrowth = 0; _heapFrames = 0;
            _gen0Start = System.GC.CollectionCount(0);
        }

        private void OnDestroy()
        {
            if (Current == this) Current = null;
            if (_app != null && _app.Input != null) { _app.Input.ScreenToWorld = null; _app.Input.PointerOverUi = null; }
            _view?.Dispose();
        }

        private void Update()
        {
            if (_sim == null) return;
            float dt = Time.unscaledDeltaTime;
            Seconds += dt;
            Record(dt);
            if (dt > 0.1f) dt = 0.1f;

            _accumulator += dt;
            int steps = 0;
            while (_accumulator >= Field.Dt && steps < 4)
            {
                _accumulator -= Field.Dt;
                InputFrame input = AutoPilotOn ? _pilot.Think(_sim, 0) : _app.Input.Sample(0);
                if (!Firing) input.fire = false;
                _inputs[0] = input;
                _watch.Restart();
                _sim.Step(_inputs);
                _watch.Stop();
                double ms = _watch.Elapsed.TotalMilliseconds;
                _simMsSum += ms; _simSteps++;
                if (ms > SimMsWorst) SimMsWorst = (float)ms;
                steps++;
                _view.HandleEvents(_sim);
                _sim.Events.Clear();
                // The stress director offers no upgrades, but a level-up must never stall the test.
                if (_sim.Phase == SimPhase.UpgradeChoice)
                    for (int i = 0; i < _sim.Players.Length; i++) if (_sim.Players[i].Choices.Count > 0) _sim.ChooseUpgrade(i, 0);
            }
            if (_accumulator > Field.Dt * 4f) _accumulator = 0f;

            EmitDecoration(dt);
            _watch.Restart();
            _view.Render(dt, dt);
            _watch.Stop();
            RenderSubmitMs = Mathf.Lerp(RenderSubmitMs, (float)_watch.Elapsed.TotalMilliseconds, 0.1f);
        }

        /// <summary>Keeps the decorative particle count at the target with long-lived drifting motes.</summary>
        private void EmitDecoration(float dt)
        {
            ParticleField ps = _view.Particles;
            int missing = TargetParticles - ps.Count;
            if (missing <= 0) return;
            _emitCarry += Mathf.Min(missing, 6000f * dt + 8f);
            int n = (int)_emitCarry;
            _emitCarry -= n;
            for (int i = 0; i < n; i++)
            {
                float x = ps.Range(-Field.HalfW, Field.HalfW), y = ps.Range(-Field.HalfH, Field.HalfH);
                float hue = ps.Next();
                Vector4 c0 = new Vector4(0.4f + 1.2f * hue, 0.9f, 1.6f - 1.2f * hue, 0.8f);
                Vector4 c1 = new Vector4(c0.x * 0.4f, c0.y * 0.4f, c0.z * 0.4f, 0f);
                ParticleKind kind = (i & 3) == 0 ? ParticleKind.Star : ((i & 3) == 1 ? ParticleKind.Spark : ParticleKind.Dot);
                ps.Shoot(x, y, ps.Range(-0.8f, 0.8f), ps.Range(-1.6f, 0.4f), ps.Range(2.5f, 5.5f), ps.Range(0.03f, 0.08f), 0.01f, c0, c1, kind);
            }
        }

        private void Record(float dt)
        {
            _frames[_frameIndex] = dt * 1000f;
            _frameIndex = (_frameIndex + 1) % Window;
            if (_frameCount < Window) _frameCount++;

            long heap = System.GC.GetTotalMemory(false);
            if (heap > _heapLast) _heapGrowth += heap - _heapLast;     // a drop means a collection ran; growth is what was allocated
            _heapLast = heap;
            _heapFrames++;

            if (_frameIndex != 0 && _frameCount == Window) return;       // refresh the read-outs once per window (and while filling)
            float sum = 0f, worst = 0f;
            for (int i = 0; i < _frameCount; i++) { float f = _frames[i]; sum += f; if (f > worst) worst = f; _sorted[i] = f; }
            System.Array.Sort(_sorted, 0, _frameCount);
            FrameMsAverage = _frameCount > 0 ? sum / _frameCount : 0f;
            FpsAverage = FrameMsAverage > 0.0001f ? 1000f / FrameMsAverage : 0f;
            FrameMsWorst = worst;
            FrameMsP99 = _frameCount > 0 ? _sorted[Mathf.Clamp(Mathf.CeilToInt(_frameCount * 0.99f) - 1, 0, _frameCount - 1)] : 0f;
            if (_simSteps > 0) { SimMsPerStep = (float)(_simMsSum / _simSteps); _simMsSum = 0; _simSteps = 0; }
            if (_heapFrames > 0) { ManagedBytesPerFrame = _heapGrowth / _heapFrames; _heapGrowth = 0; _heapFrames = 0; }
            Gen0Collections = System.GC.CollectionCount(0) - _gen0Start;
        }

        /// <summary>A plain-text report of the current measurements (copied to the log by the "Log report" button).</summary>
        public string Report()
        {
            return "CAPYBARA Space Force stress test"
                + "\n  device: " + SystemInfo.deviceModel + " / " + SystemInfo.graphicsDeviceName + " / " + SystemInfo.operatingSystem
                + "\n  resolution: " + Screen.width + "x" + Screen.height + "  quality: " + RenderKit.Quality
                + "\n  load: bullets " + Bullets + " (target " + TargetBullets + "), enemies " + Enemies + " (target " + TargetEnemies + "), shots " + Shots + ", particles " + Particles + " (target " + TargetParticles + ")"
                + "\n  frame: average " + FrameMsAverage.ToString("0.00") + " ms (" + FpsAverage.ToString("0.0") + " fps), 99th percentile " + FrameMsP99.ToString("0.00") + " ms, worst " + FrameMsWorst.ToString("0.00") + " ms over " + _frameCount + " frames"
                + "\n  simulation: " + SimMsPerStep.ToString("0.000") + " ms per step (worst " + SimMsWorst.ToString("0.000") + " ms)"
                + "\n  batch building: " + RenderSubmitMs.ToString("0.00") + " ms per frame, model draw calls " + ActorDrawCalls + ", dropped quads " + DroppedQuads
                + "\n  managed heap growth: " + ManagedBytesPerFrame + " bytes per frame, generation-0 collections " + Gen0Collections + " in " + Seconds.ToString("0") + " s";
        }
    }
}
