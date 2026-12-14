// Compile-check stand-ins for the handful of Universal Render Pipeline members used by Scripts/GameUrp.
// Signatures are copied from the package source that ships with the pinned Editor
// (Resources/PackageManager/BuiltInPackages/com.unity.render-pipelines.core and …universal). They exist only
// so the compile check can verify our calls without building the whole pipeline; they are never shipped.
using UnityEngine;

namespace UnityEngine.Rendering
{
    public abstract class VolumeParameter { public virtual bool overrideState { get; set; } }

    public class VolumeParameter<T> : VolumeParameter
    {
        public virtual T value { get; set; }
        public void Override(T x) { overrideState = true; value = x; }
    }

    public class FloatParameter : VolumeParameter<float> { }
    public class MinFloatParameter : FloatParameter { public MinFloatParameter(float value, float min, bool overrideState = false) { } }
    public class ClampedFloatParameter : FloatParameter { public ClampedFloatParameter(float value, float min, float max, bool overrideState = false) { } }
    public class BoolParameter : VolumeParameter<bool> { public BoolParameter(bool value, bool overrideState = false) { } }

    public class VolumeComponent : ScriptableObject { public bool active = true; }

    public sealed class VolumeProfile : ScriptableObject
    {
        public T Add<T>(bool overrides = false) where T : VolumeComponent => ScriptableObject.CreateInstance<T>();
        public bool TryGet<T>(out T component) where T : VolumeComponent { component = null; return false; }
    }

    public class Volume : MonoBehaviour
    {
        public bool isGlobal { get; set; }
        public float priority = 0f;
        public VolumeProfile sharedProfile = null;
        public VolumeProfile profile { get; set; }
    }
}

namespace UnityEngine.Rendering.Universal
{
    public sealed class Bloom : VolumeComponent
    {
        public MinFloatParameter threshold = new MinFloatParameter(0.9f, 0f);
        public MinFloatParameter intensity = new MinFloatParameter(0f, 0f);
        public ClampedFloatParameter scatter = new ClampedFloatParameter(0.7f, 0f, 1f);
        public BoolParameter highQualityFiltering = new BoolParameter(false);
    }

    public enum TonemappingMode { None, Neutral, ACES }
    public sealed class TonemappingModeParameter : VolumeParameter<TonemappingMode> { public TonemappingModeParameter(TonemappingMode value, bool overrideState = false) { } }
    public sealed class Tonemapping : VolumeComponent { public TonemappingModeParameter mode = new TonemappingModeParameter(TonemappingMode.None); }

    public class UniversalAdditionalCameraData : MonoBehaviour { public bool renderPostProcessing { get; set; } }

    public static class CameraExtensions
    {
        public static UniversalAdditionalCameraData GetUniversalAdditionalCameraData(this Camera camera) => null;
    }
}
