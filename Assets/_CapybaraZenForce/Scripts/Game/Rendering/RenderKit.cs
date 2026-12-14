using UnityEngine;
using Sim = CapybaraZenForce.Sim;

namespace CapybaraZenForce.Game
{
    public enum QualityTier { Low = 0, Medium = 1, High = 2 }

    /// <summary>
    /// Shaders, shared materials and the global shader state (time, quality, light, accessibility styles).
    /// Shaders are loaded from Resources so they are always included in player builds.
    /// </summary>
    public static class RenderKit
    {
        public static Shader ShapesShader, BeamShader, ToonShader, BackdropShader;
        public static Material Toon;
        public static QualityTier Quality = QualityTier.High;
        public static float GlowScale = 1f;
        public static bool Ready { get; private set; }
        /// <summary>Wrapped shader clock. It stops with the simulation when the game is paused.</summary>
        public static float Clock { get; private set; }

        private static readonly int IdTime = Shader.PropertyToID("_CZF_Time");
        private static readonly int IdQuality = Shader.PropertyToID("_CZF_Quality");
        private static readonly int IdBeamTune = Shader.PropertyToID("_CZF_BeamTune");
        private static readonly int IdBulletStyle = Shader.PropertyToID("_CZF_BulletStyle");
        private static readonly int IdLightDir = Shader.PropertyToID("_CZF_LightDir");
        private static readonly int IdLightColour = Shader.PropertyToID("_CZF_LightColour");
        public static readonly int IdTint = Shader.PropertyToID("_Tint");
        public static readonly int IdFx = Shader.PropertyToID("_Fx");
        public static readonly int IdOutlineWidth = Shader.PropertyToID("_OutlineWidth");
        public static readonly int IdBackdrop = Shader.PropertyToID("_CZF_Backdrop");
        public static readonly int IdSkyTop = Shader.PropertyToID("_CZF_SkyTop");
        public static readonly int IdSkyBottom = Shader.PropertyToID("_CZF_SkyBottom");
        public static readonly int IdGround = Shader.PropertyToID("_CZF_Ground");
        public static readonly int IdAccent = Shader.PropertyToID("_CZF_Accent");
        public static readonly int IdFog = Shader.PropertyToID("_CZF_Fog");

        /// <summary>Beam look controls; BeamLab edits these live.</summary>
        public static Vector4 BeamTune = new Vector4(1f, 1f, 1f, 1f);     // core, halo, flow speed, noise frequency
        public static Vector4 BulletStyle = new Vector4(1f, 1f, 0f, 0f);  // outline width, glow, high contrast

        public static void Initialise()
        {
            if (Ready) return;
            ShapesShader = Load("CzfShapes", "CZF/Shapes");
            BeamShader = Load("CzfBeam", "CZF/Beam");
            ToonShader = Load("CzfToon", "CZF/Toon");
            BackdropShader = Load("CzfBackdrop", "CZF/Backdrop");
            Toon = new Material(ToonShader) { name = "CZF Toon", enableInstancing = true, hideFlags = HideFlags.HideAndDontSave };
            Ready = true;
            SetLight(new Vector3(-0.45f, 0.55f, -0.70f), new Color(1.0f, 0.96f, 0.90f), 0.62f);
            Push();
        }

        private static Shader Load(string resource, string shaderName)
        {
            Shader s = Resources.Load<Shader>("Shaders/" + resource);
            if (s == null) s = Shader.Find(shaderName);
            if (s == null)
            {
                Debug.LogError("[CAPYBARA Space Force] Shader " + shaderName + " is missing; using the error shader.");
                s = Shader.Find("Hidden/InternalErrorShader");
            }
            return s;
        }

        /// <summary>A material instance of one of the batch shaders at a given place in the draw order.</summary>
        public static Material BatchMaterial(Shader shader, string name, int renderQueue)
        {
            return new Material(shader) { name = name, renderQueue = renderQueue, hideFlags = HideFlags.HideAndDontSave };
        }

        public static void SetLight(Vector3 towardsLight, Color colour, float ambient)
        {
            Vector3 d = towardsLight.normalized;
            Shader.SetGlobalVector(IdLightDir, new Vector4(d.x, d.y, d.z, 0f));
            Shader.SetGlobalVector(IdLightColour, new Vector4(colour.r, colour.g, colour.b, ambient));
        }

        /// <summary>Advances the shader clock (call once per rendered frame with the scaled, pausable delta).</summary>
        public static void Tick(float dt)
        {
            Clock += dt;
            if (Clock > 1200f) Clock -= 1200f;      // keep float precision in the shaders; a wrap is a one-frame pattern jump
            Push();
        }

        public static void Push()
        {
            Shader.SetGlobalFloat(IdTime, Clock);
            Shader.SetGlobalVector(IdQuality, new Vector4((float)Quality, GlowScale, 0f, 0f));
            Shader.SetGlobalVector(IdBeamTune, BeamTune);
            Shader.SetGlobalVector(IdBulletStyle, BulletStyle);
        }

        /// <summary>Applies one of the three quality profiles (URP asset + shader detail).</summary>
        public static void ApplyQuality(QualityTier tier)
        {
            Quality = tier;
            int levels = QualitySettings.names.Length;
            int index = Mathf.Clamp((int)tier, 0, Mathf.Max(0, levels - 1));
            if (QualitySettings.GetQualityLevel() != index) QualitySettings.SetQualityLevel(index, true);
            Push();
        }

        // ---- colour helpers (content colours are sRGB 0xRRGGBB) ------------------------------------------------------
        public static Color Rgb(uint hex, float a = 1f)
        {
            Color32 c = new Color32((byte)((hex >> 16) & 255), (byte)((hex >> 8) & 255), (byte)(hex & 255), 255);
            Color lin = ((Color)c).linear;
            lin.a = a;
            return lin;
        }

        public static Vector4 Vec(uint hex, float a = 1f)
        {
            Color c = Rgb(hex, a);
            return new Vector4(c.r, c.g, c.b, a);
        }

        public static Vector4 Vec(uint hex, float intensity, float a)
        {
            Color c = Rgb(hex, a);
            return new Vector4(c.r * intensity, c.g * intensity, c.b * intensity, a);
        }
    }
}
