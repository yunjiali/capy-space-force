using System;
using UnityEngine;

namespace CapybaraZenForce.Game
{
    /// <summary>
    /// Presentation tuning that designers may change without touching code: what each quality profile costs and
    /// shows. Gameplay never reads this (collision, telegraphs and timing are identical on every profile). The
    /// asset lives at Resources/Config/PresentationConfig; when it is absent the defaults below are used, so the
    /// game also runs in a project where Build Game Content has not been executed yet.
    /// </summary>
    [CreateAssetMenu(menuName = "CAPYBARA Space Force/Presentation Config", fileName = "PresentationConfig")]
    public sealed class PresentationConfig : ScriptableObject
    {
        [Serializable]
        public sealed class Tier
        {
            [Tooltip("Decorative particle pool size (effects beyond it are skipped, never gameplay markers).")]
            public int particleCapacity = 12000;
            [Tooltip("URP bloom intensity (0 switches bloom off).")]
            public float bloomIntensity = 0.8f;
            [Range(0f, 1f)] public float bloomScatter = 0.72f;
            [Tooltip("Share of the background scenery props that is drawn.")]
            [Range(0f, 1f)] public float sceneryDensity = 1f;
            [Tooltip("Multiplier on the in-shader glow of beams, bullets and pickups.")]
            public float glowScale = 1f;
            [Tooltip("Menu stage particle pool size.")]
            public int stageParticles = 1024;
        }

        public Tier low = new Tier { particleCapacity = 3000, bloomIntensity = 0f, bloomScatter = 0.6f, sceneryDensity = 0.4f, glowScale = 0.85f, stageParticles = 256 };
        public Tier medium = new Tier { particleCapacity = 7000, bloomIntensity = 0.55f, bloomScatter = 0.62f, sceneryDensity = 0.7f, glowScale = 1f, stageParticles = 512 };
        public Tier high = new Tier { particleCapacity = 12000, bloomIntensity = 0.8f, bloomScatter = 0.72f, sceneryDensity = 1f, glowScale = 1f, stageParticles = 1024 };

        [Tooltip("Bloom threshold in HDR units: only the over-bright cores of beams and bullets bloom.")]
        public float bloomThreshold = 1f;
        [Tooltip("Longest frame time the mission will simulate in one go (seconds); longer hitches are dropped.")]
        public float maxFrameTime = 0.1f;

        private static PresentationConfig _active;

        public static PresentationConfig Active
        {
            get
            {
                if (_active != null) return _active;
                _active = Resources.Load<PresentationConfig>("Config/PresentationConfig");
                if (_active == null)
                {
                    _active = CreateInstance<PresentationConfig>();
                    _active.name = "PresentationConfig (defaults)";
                    _active.hideFlags = HideFlags.HideAndDontSave;
                }
                return _active;
            }
        }

        public Tier For(QualityTier tier)
        {
            switch (tier) { case QualityTier.Low: return low; case QualityTier.Medium: return medium; default: return high; }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { _active = null; }
    }
}
