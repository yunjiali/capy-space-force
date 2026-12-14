using CapybaraZenForce.Sim;
using UnityEngine;

namespace CapybaraZenForce.Game
{
    /// <summary>
    /// The scrolling world backdrop: one full-view quad drawn by the CZF/Backdrop shader (twelve procedural
    /// styles, one per world) coloured by the world's palette. Backdrops are deliberately low in contrast so
    /// that bullets, beams and aircraft always read clearly on top.
    /// </summary>
    public sealed class BackdropRenderer
    {
        private static readonly string[] StyleOrder =
        {
            "orange_island", "emerald_amazon", "candy_cosmos", "ocean_of_dreams", "frost_kingdom", "volcano_realm",
            "sky_temple", "cyber_city", "asteroid_frontier", "gravity_galaxy", "dream_wonderland", "nightmare_citadel",
        };

        public const int StyleMenu = 12;         // calm night sky used behind menus and the laboratories

        private readonly GameObject _go;
        private readonly Mesh _mesh;
        private readonly Material _material;

        public int Style { get; private set; } = StyleMenu;
        public float Scroll;
        public float ScrollSpeed = 2.2f;
        public float Brightness = 1f;
        public float ZenBlend;                   // smoothed 0..1

        public BackdropRenderer(Transform parent)
        {
            _material = RenderKit.BatchMaterial(RenderKit.BackdropShader, "Backdrop", 1000);
            _mesh = new Mesh { name = "Backdrop", hideFlags = HideFlags.HideAndDontSave };
            _mesh.vertices = new[] { new Vector3(-40f, -40f, 60f), new Vector3(40f, -40f, 60f), new Vector3(-40f, 40f, 60f), new Vector3(40f, 40f, 60f) };
            _mesh.triangles = new[] { 0, 2, 1, 1, 2, 3 };
            _mesh.bounds = new Bounds(Vector3.zero, new Vector3(1000f, 1000f, 1000f));
            _go = new GameObject("Backdrop");
            _go.transform.SetParent(parent, false);
            _go.AddComponent<MeshFilter>().sharedMesh = _mesh;
            MeshRenderer r = _go.AddComponent<MeshRenderer>();
            r.sharedMaterial = _material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            SetMenuStyle();
        }

        public void Dispose()
        {
            if (_go != null) Object.Destroy(_go);
            if (_mesh != null) Object.Destroy(_mesh);
        }

        public static int StyleFor(string worldId)
        {
            for (int i = 0; i < StyleOrder.Length; i++) if (StyleOrder[i] == worldId) return i;
            return StyleMenu;
        }

        public void SetWorld(WorldDef world)
        {
            if (world == null) { SetMenuStyle(); return; }
            Style = StyleFor(world.Id);
            ScrollSpeed = world.ScrollSpeed;
            SetPalette(world.SkyTop, world.SkyBottom, world.Ground, world.Accent, world.Fog);
            // The key light picks up a little of the world's accent so that models sit in their surroundings.
            Color accent = RenderKit.Rgb(world.Accent);
            RenderKit.SetLight(new Vector3(-0.45f, 0.55f, -0.70f), Color.Lerp(new Color(1f, 0.97f, 0.92f), accent, 0.18f), 0.62f);
        }

        public void SetMenuStyle()
        {
            Style = StyleMenu;
            ScrollSpeed = 0.6f;
            SetPalette(0x10163A, 0x241B4D, 0x0B0F26, 0xFFB03D, 0x3A2F6B);
            RenderKit.SetLight(new Vector3(-0.45f, 0.55f, -0.70f), new Color(1f, 0.96f, 0.90f), 0.62f);
        }

        public void SetPalette(uint top, uint bottom, uint ground, uint accent, uint fog)
        {
            Shader.SetGlobalVector(RenderKit.IdSkyTop, RenderKit.Vec(top));
            Shader.SetGlobalVector(RenderKit.IdSkyBottom, RenderKit.Vec(bottom));
            Shader.SetGlobalVector(RenderKit.IdGround, RenderKit.Vec(ground));
            Shader.SetGlobalVector(RenderKit.IdAccent, RenderKit.Vec(accent));
            Shader.SetGlobalVector(RenderKit.IdFog, RenderKit.Vec(fog));
        }

        public void Tick(float dt, bool zen)
        {
            Scroll += ScrollSpeed * dt;
            if (Scroll > 4096f) Scroll -= 4096f;
            ZenBlend = Mathf.MoveTowards(ZenBlend, zen ? 1f : 0f, dt * 2.5f);
            Shader.SetGlobalVector(RenderKit.IdBackdrop, new Vector4(Style, Scroll, Brightness, ZenBlend));
        }
    }
}
