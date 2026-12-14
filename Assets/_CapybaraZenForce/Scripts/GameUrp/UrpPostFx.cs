using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CapybaraZenForce.Game
{
    /// <summary>
    /// URP post-processing for the game: one global volume, created in code, carrying bloom and a neutral
    /// tone-map. Kept in its own assembly so only this file depends on the Universal Render Pipeline.
    /// </summary>
    public sealed class UrpPostFx : IPostFxBackend
    {
        private Volume _volume;
        private VolumeProfile _profile;
        private Bloom _bloom;
        private Tonemapping _tonemapping;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            PostFx.Backend = new UrpPostFx();
        }

        private void Ensure()
        {
            if (_volume != null) return;
            GameObject go = new GameObject("CZF Post-processing");
            Object.DontDestroyOnLoad(go);
            _volume = go.AddComponent<Volume>();
            _volume.isGlobal = true;
            _volume.priority = 10f;
            _profile = ScriptableObject.CreateInstance<VolumeProfile>();
            _profile.hideFlags = HideFlags.HideAndDontSave;
            _volume.sharedProfile = _profile;
            _bloom = _profile.Add<Bloom>(true);
            _bloom.highQualityFiltering.Override(false);
            _tonemapping = _profile.Add<Tonemapping>(true);
            _tonemapping.mode.Override(TonemappingMode.Neutral);
        }

        public void Apply(Camera camera, float bloomIntensity, float bloomThreshold, float bloomScatter)
        {
            Ensure();
            bool on = bloomIntensity > 0.001f;
            _bloom.active = on;
            _bloom.intensity.Override(Mathf.Max(0f, bloomIntensity));
            _bloom.threshold.Override(Mathf.Max(0f, bloomThreshold));
            _bloom.scatter.Override(Mathf.Clamp01(bloomScatter));
            if (camera != null)
            {
                UniversalAdditionalCameraData data = camera.GetUniversalAdditionalCameraData();
                if (data != null) data.renderPostProcessing = true;
            }
        }
    }
}
