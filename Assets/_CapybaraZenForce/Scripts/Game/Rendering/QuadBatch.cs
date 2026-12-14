using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace CapybaraZenForce.Game
{
    /// <summary>Vertex layout shared by the CZF/Shapes and CZF/Beam shaders: a position and four free vector channels.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct QuadVertex
    {
        public Vector3 pos;
        public Vector4 uv0, uv1, uv2, uv3;
    }

    /// <summary>
    /// A dynamic mesh of camera-plane quads that is refilled every frame and drawn in one call. No per-quad objects and
    /// no allocations after construction: this is how thousands of bullets, shots and particles are rendered.
    /// </summary>
    public sealed class QuadBatch
    {
        public readonly Mesh Mesh;
        public readonly GameObject Go;
        public readonly MeshRenderer Renderer;
        public readonly int Capacity;
        private readonly QuadVertex[] _verts;
        private int _quads;
        private static readonly VertexAttributeDescriptor[] Layout =
        {
            new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.Float32, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord2, VertexAttributeFormat.Float32, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord3, VertexAttributeFormat.Float32, 4)
        };
        private const MeshUpdateFlags Quiet = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers | MeshUpdateFlags.DontResetBoneBounds;

        public int Count => _quads;
        public int Dropped { get; private set; }

        public QuadBatch(string name, int capacity, Material material, Transform parent, float z)
        {
            Capacity = capacity;
            _verts = new QuadVertex[capacity * 4];
            Mesh = new Mesh { name = name, hideFlags = HideFlags.HideAndDontSave };
            Mesh.MarkDynamic();
            Mesh.SetVertexBufferParams(capacity * 4, Layout);
            bool wide = capacity * 4 > 65535;
            Mesh.SetIndexBufferParams(capacity * 6, wide ? IndexFormat.UInt32 : IndexFormat.UInt16);
            if (wide)
            {
                int[] idx = new int[capacity * 6];
                for (int i = 0, v = 0; i < idx.Length; i += 6, v += 4) { idx[i] = v; idx[i + 1] = v + 1; idx[i + 2] = v + 2; idx[i + 3] = v + 2; idx[i + 4] = v + 1; idx[i + 5] = v + 3; }
                Mesh.SetIndexBufferData(idx, 0, 0, idx.Length, Quiet);
            }
            else
            {
                ushort[] idx = new ushort[capacity * 6];
                for (int i = 0, v = 0; i < idx.Length; i += 6, v += 4) { idx[i] = (ushort)v; idx[i + 1] = (ushort)(v + 1); idx[i + 2] = (ushort)(v + 2); idx[i + 3] = (ushort)(v + 2); idx[i + 4] = (ushort)(v + 1); idx[i + 5] = (ushort)(v + 3); }
                Mesh.SetIndexBufferData(idx, 0, 0, idx.Length, Quiet);
            }
            Mesh.subMeshCount = 1;
            Mesh.SetSubMesh(0, new SubMeshDescriptor(0, 0, MeshTopology.Triangles), Quiet);
            Mesh.bounds = new Bounds(Vector3.zero, new Vector3(400f, 400f, 400f));

            Go = new GameObject(name);
            Go.transform.SetParent(parent, false);
            Go.transform.localPosition = new Vector3(0f, 0f, z);
            Go.AddComponent<MeshFilter>().sharedMesh = Mesh;
            Renderer = Go.AddComponent<MeshRenderer>();
            Renderer.sharedMaterial = material;
            Renderer.shadowCastingMode = ShadowCastingMode.Off;
            Renderer.receiveShadows = false;
            Renderer.lightProbeUsage = LightProbeUsage.Off;
            Renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            Renderer.allowOcclusionWhenDynamic = false;
        }

        public void Begin() { _quads = 0; }

        /// <summary>Adds a quad centred on (x, y) with half-extent axes (ax, ay) and (bx, by). Local coordinates run −1..1 scaled by (lx, ly) plus (ox, oy).</summary>
        public void Add(float x, float y, float ax, float ay, float bx, float by, float lx, float ly, float ox, float oy, float code, float param, in Vector4 uv1, in Vector4 uv2, in Vector4 uv3)
        {
            if (_quads >= Capacity) { Dropped++; return; }
            int v = _quads * 4;
            _quads++;
            ref QuadVertex v0 = ref _verts[v];
            v0.pos = new Vector3(x - ax - bx, y - ay - by, 0f); v0.uv0 = new Vector4(-lx + ox, -ly + oy, code, param); v0.uv1 = uv1; v0.uv2 = uv2; v0.uv3 = uv3;
            ref QuadVertex v1 = ref _verts[v + 1];
            v1.pos = new Vector3(x + ax - bx, y + ay - by, 0f); v1.uv0 = new Vector4(lx + ox, -ly + oy, code, param); v1.uv1 = uv1; v1.uv2 = uv2; v1.uv3 = uv3;
            ref QuadVertex v2 = ref _verts[v + 2];
            v2.pos = new Vector3(x - ax + bx, y - ay + by, 0f); v2.uv0 = new Vector4(-lx + ox, ly + oy, code, param); v2.uv1 = uv1; v2.uv2 = uv2; v2.uv3 = uv3;
            ref QuadVertex v3 = ref _verts[v + 3];
            v3.pos = new Vector3(x + ax + bx, y + ay + by, 0f); v3.uv0 = new Vector4(lx + ox, ly + oy, code, param); v3.uv1 = uv1; v3.uv2 = uv2; v3.uv3 = uv3;
        }

        /// <summary>A square of half-size <paramref name="r"/> rotated so that local +x points along (dirX, dirY) (a unit vector).</summary>
        public void AddSprite(float x, float y, float r, float dirX, float dirY, float code, float param, in Vector4 uv1, in Vector4 uv2, in Vector4 uv3)
        {
            Add(x, y, dirX * r, dirY * r, -dirY * r, dirX * r, 1f, 1f, 0f, 0f, code, param, uv1, uv2, uv3);
        }

        /// <summary>
        /// A strip from (x0, y0) to (x1, y1) of half-width <paramref name="halfWidth"/>, extended by <paramref name="pad"/> at both ends.
        /// Local x runs along the strip in world units (0 at the start); local y runs −localHalf..localHalf across it.
        /// The beam shader overwrites uv0.zw, so those are passed separately.
        /// </summary>
        public void AddStrip(float x0, float y0, float x1, float y1, float halfWidth, float pad, float localHalf, float z, float w, in Vector4 uv1, in Vector4 uv2, in Vector4 uv3)
        {
            float dx = x1 - x0, dy = y1 - y0;
            float len = Mathf.Sqrt(dx * dx + dy * dy);
            if (len < 1e-4f) { dx = 0f; dy = 1f; len = 1e-4f; } else { dx /= len; dy /= len; }
            float half = len * 0.5f + pad;
            Add((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, dx * half, dy * half, -dy * halfWidth, dx * halfWidth, half, localHalf, len * 0.5f, 0f, z, w, uv1, uv2, uv3);
        }

        public void End()
        {
            if (_quads > 0) Mesh.SetVertexBufferData(_verts, 0, 0, _quads * 4, 0, Quiet);
            Mesh.SetSubMesh(0, new SubMeshDescriptor(0, _quads * 6, MeshTopology.Triangles), Quiet);
        }

        public void Dispose()
        {
            if (Go != null) Object.Destroy(Go);
            if (Mesh != null) Object.Destroy(Mesh);
        }
    }
}
