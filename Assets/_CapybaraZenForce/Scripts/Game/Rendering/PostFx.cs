using UnityEngine;

namespace CapybaraZenForce.Game
{
    /// <summary>
    /// What the game needs from the render pipeline's post-processing. The URP implementation lives in its own
    /// small assembly (CapybaraZenForce.Game.Urp) so that the rest of the runtime has no pipeline dependency.
    /// </summary>
    public interface IPostFxBackend
    {
        /// <summary>Applies bloom to the camera's global volume. An intensity of zero switches bloom off.</summary>
        void Apply(Camera camera, float bloomIntensity, float bloomThreshold, float bloomScatter);
    }

    /// <summary>
    /// Post-processing facade. The beams, bullets and pickups already carry their own glow in the shaders, so the
    /// game remains readable with no backend at all (low quality profile, or a pipeline without bloom); bloom adds
    /// the soft HDR spill on top.
    /// </summary>
    public static class PostFx
    {
        public static IPostFxBackend Backend;
        /// <summary>Player / laboratory multiplier on the profile's bloom intensity.</summary>
        public static float BloomScale = 1f;
        public static bool Available => Backend != null;

        /// <summary>Bloom intensity of the active quality profile (low has none by default: it costs several full-screen passes).</summary>
        public static float ProfileIntensity(QualityTier tier) => PresentationConfig.Active.For(tier).bloomIntensity;

        public static void Apply(Camera camera)
        {
            if (Backend == null || camera == null) return;
            float intensity = ProfileIntensity(RenderKit.Quality) * Mathf.Max(0f, BloomScale);
            PresentationConfig config = PresentationConfig.Active;
            Backend.Apply(camera, intensity, config.bloomThreshold, config.For(RenderKit.Quality).bloomScatter);
        }
    }
}
