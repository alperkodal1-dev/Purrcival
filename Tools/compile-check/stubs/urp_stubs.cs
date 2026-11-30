// SADECE derleme kontrolü için URP sahte tanımları (Unity'de gerçek URP paketi kullanılır)
namespace UnityEngine.Rendering
{
    public class VolumeComponent : ScriptableObject { public bool active = true; }
    public class VolumeParameter<T> { public T value; public bool overrideState; public virtual void Override(T x) { value = x; overrideState = true; } }
    public class FloatParameter : VolumeParameter<float> { }
    public class MinFloatParameter : VolumeParameter<float> { }
    public class ClampedFloatParameter : VolumeParameter<float> { }
    public class ColorParameter : VolumeParameter<Color> { }
    public class VolumeProfile : ScriptableObject
    {
        public T Add<T>(bool overrides = false) where T : VolumeComponent => null;
        public bool TryGet<T>(out T component) where T : VolumeComponent { component = null; return false; }
    }
    public class Volume : MonoBehaviour { public bool isGlobal; public float priority; public float weight = 1; public VolumeProfile profile; public VolumeProfile sharedProfile; }
}
namespace UnityEngine.Rendering.Universal
{
    public enum TonemappingMode { None, Neutral, ACES }
    public class TonemappingModeParameter : UnityEngine.Rendering.VolumeParameter<TonemappingMode> { }
    public class Bloom : UnityEngine.Rendering.VolumeComponent { public UnityEngine.Rendering.MinFloatParameter threshold, intensity; public UnityEngine.Rendering.ClampedFloatParameter scatter; public UnityEngine.Rendering.ColorParameter tint; }
    public class Tonemapping : UnityEngine.Rendering.VolumeComponent { public TonemappingModeParameter mode; }
    public class Vignette : UnityEngine.Rendering.VolumeComponent { public UnityEngine.Rendering.ClampedFloatParameter intensity, smoothness; public UnityEngine.Rendering.ColorParameter color; }
    public class ColorAdjustments : UnityEngine.Rendering.VolumeComponent { public UnityEngine.Rendering.FloatParameter postExposure; public UnityEngine.Rendering.ClampedFloatParameter contrast, saturation; public UnityEngine.Rendering.ColorParameter colorFilter; }
    public enum AntialiasingMode { None, FastApproximateAntialiasing, SubpixelMorphologicalAntiAliasing }
    public class UniversalAdditionalCameraData : MonoBehaviour { public bool renderPostProcessing; public AntialiasingMode antialiasing; public bool renderShadows = true; }
    public static class CameraExtensions { public static UniversalAdditionalCameraData GetUniversalAdditionalCameraData(this Camera c) => null; }
    public class UniversalRenderPipelineAsset : UnityEngine.Rendering.RenderPipelineAsset { public float shadowDistance { get; set; } public float renderScale { get; set; } public int msaaSampleCount { get; set; } public override UnityEngine.Rendering.RenderPipeline CreatePipeline() => null; }
}
