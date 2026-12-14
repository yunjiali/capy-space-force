using System.Collections.Generic;
using CapybaraZenForce.Sim.Procedural;
using UnityEngine;

namespace CapybaraZenForce.Game
{
    /// <summary>
    /// Turns the engine-free procedural <see cref="MeshData"/> models into Unity meshes, once, and keeps them.
    ///
    /// Model space is right-handed with Z towards the viewer; the gameplay camera looks along +Z, so a model's
    /// "up" becomes −Z here. Mirroring one axis flips the handedness, hence the swapped triangle winding.
    /// Vertex colours are authored in sRGB and converted to linear; alpha carries the emission mask.
    /// </summary>
    public static class MeshCache
    {
        private static readonly Dictionary<string, Mesh> Cache = new Dictionary<string, Mesh>(256);
        private static readonly List<Vector3> Positions = new List<Vector3>(4096);
        private static readonly List<Vector3> Normals = new List<Vector3>(4096);
        private static readonly List<Color> Colours = new List<Color>(4096);
        private static readonly List<int> Indices = new List<int>(16384);

        public static int Count => Cache.Count;
        public static long Triangles { get; private set; }

        public static bool TryGet(string key, out Mesh mesh) => Cache.TryGetValue(key, out mesh);

        public static Mesh Get(string key, System.Func<MeshData> build)
        {
            if (Cache.TryGetValue(key, out Mesh mesh) && mesh != null) return mesh;
            MeshData data = null;
            try { data = build(); }
            catch (System.Exception e) { Debug.LogError("[CAPYBARA Space Force] Model '" + key + "' failed to build: " + e.Message); }
            mesh = data != null && data.VertexCount > 0 ? Convert(data, key) : Fallback();
            Cache[key] = mesh;
            return mesh;
        }

        public static Mesh Convert(MeshData data, string name)
        {
            Positions.Clear(); Normals.Clear(); Colours.Clear(); Indices.Clear();
            int n = data.VertexCount;
            List<float> p = data.Positions, nr = data.Normals;
            List<uint> c = data.Colours;
            for (int i = 0; i < n; i++)
            {
                int k = i * 3;
                Positions.Add(new Vector3(p[k], p[k + 1], -p[k + 2]));
                Normals.Add(new Vector3(nr[k], nr[k + 1], -nr[k + 2]));
                uint argb = c[i];
                Color32 srgb = new Color32((byte)((argb >> 16) & 255), (byte)((argb >> 8) & 255), (byte)(argb & 255), 255);
                Color lin = ((Color)srgb).linear;
                lin.a = ((argb >> 24) & 255) / 255f;
                Colours.Add(lin);
            }
            List<int> idx = data.Indices;
            for (int i = 0; i + 2 < idx.Count; i += 3) { Indices.Add(idx[i]); Indices.Add(idx[i + 2]); Indices.Add(idx[i + 1]); }

            Mesh mesh = new Mesh { name = name, hideFlags = HideFlags.HideAndDontSave };
            if (n > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(Positions);
            mesh.SetNormals(Normals);
            mesh.SetColors(Colours);
            mesh.SetTriangles(Indices, 0, true);
            mesh.UploadMeshData(true);
            Triangles += Indices.Count / 3;
            return mesh;
        }

        private static Mesh _fallback;

        /// <summary>A plain octahedron, so that a broken model recipe is visible rather than invisible.</summary>
        public static Mesh Fallback()
        {
            if (_fallback != null) return _fallback;
            MeshData d = new MeshData(6, 24);
            float[] v = { 0.4f, 0, 0, -0.4f, 0, 0, 0, 0.4f, 0, 0, -0.4f, 0, 0, 0, 0.4f, 0, 0, -0.4f };
            for (int i = 0; i < 6; i++)
            {
                d.Positions.Add(v[i * 3]); d.Positions.Add(v[i * 3 + 1]); d.Positions.Add(v[i * 3 + 2]);
                Vector3 nn = new Vector3(v[i * 3], v[i * 3 + 1], v[i * 3 + 2]).normalized;
                d.Normals.Add(nn.x); d.Normals.Add(nn.y); d.Normals.Add(nn.z);
                d.Colours.Add(0x00FF66CC);
            }
            int[] t = { 0, 2, 4, 2, 1, 4, 1, 3, 4, 3, 0, 4, 2, 0, 5, 1, 2, 5, 3, 1, 5, 0, 3, 5 };
            d.Indices.AddRange(t);
            _fallback = Convert(d, "fallback");
            return _fallback;
        }

        public static void Clear()
        {
            foreach (var kv in Cache) if (kv.Value != null && kv.Value != _fallback) Object.Destroy(kv.Value);
            Cache.Clear();
            Triangles = 0;
        }
    }
}
