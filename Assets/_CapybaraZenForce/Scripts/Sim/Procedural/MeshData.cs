using System;
using System.Collections.Generic;

namespace CapybaraZenForce.Sim.Procedural
{
    /// <summary>
    /// An engine-free triangle mesh. The Unity layer copies these lists into a <c>UnityEngine.Mesh</c>
    /// and draws it with the toon shader, which reads vertex colours only (no textures, no UVs).
    ///
    /// Conventions (every model in <see cref="ModelLibrary"/> follows them):
    ///   * right-handed, X = right, Y = forward (the nose points to +Y), Z = up towards the viewer;
    ///   * triangles are counter-clockwise when seen from outside;
    ///   * colours are 0xAARRGGBB where RGB is the albedo and A is the emission mask
    ///     (0 = matte … 255 = fully self-lit: engines, lamps, machine eyes, crystals).
    /// </summary>
    public sealed class MeshData
    {
        /// <summary>x, y, z per vertex.</summary>
        public readonly List<float> Positions;
        /// <summary>x, y, z per vertex, unit length.</summary>
        public readonly List<float> Normals;
        /// <summary>0xAARRGGBB per vertex (A = emission mask).</summary>
        public readonly List<uint> Colours;
        /// <summary>Triangle list, counter-clockwise when seen from outside.</summary>
        public readonly List<int> Indices;

        private int _boundsStamp = -1;
        private float _radius, _minX, _maxX, _minY, _maxY, _minZ, _maxZ;

        public MeshData() : this(0, 0) { }

        public MeshData(int vertexCapacity, int indexCapacity)
        {
            Positions = new List<float>(vertexCapacity * 3);
            Normals = new List<float>(vertexCapacity * 3);
            Colours = new List<uint>(vertexCapacity);
            Indices = new List<int>(indexCapacity);
        }

        public int VertexCount => Positions.Count / 3;
        public int TriangleCount => Indices.Count / 3;

        /// <summary>Largest distance of any vertex from the origin, measured in the XY plane (the gameplay footprint).</summary>
        public float Radius { get { EnsureBounds(); return _radius; } }
        public float MinX { get { EnsureBounds(); return _minX; } }
        public float MaxX { get { EnsureBounds(); return _maxX; } }
        public float MinY { get { EnsureBounds(); return _minY; } }
        public float MaxY { get { EnsureBounds(); return _maxY; } }
        public float MinZ { get { EnsureBounds(); return _minZ; } }
        public float MaxZ { get { EnsureBounds(); return _maxZ; } }

        /// <summary>Call after editing <see cref="Positions"/> in place (appending is detected automatically).</summary>
        public void InvalidateBounds() => _boundsStamp = -1;

        private void EnsureBounds()
        {
            if (_boundsStamp == Positions.Count) return;
            _boundsStamp = Positions.Count;
            _radius = 0f;
            if (Positions.Count < 3)
            {
                _minX = _maxX = _minY = _maxY = _minZ = _maxZ = 0f;
                return;
            }
            float r2 = 0f;
            _minX = _minY = _minZ = float.MaxValue;
            _maxX = _maxY = _maxZ = float.MinValue;
            for (int i = 0; i + 2 < Positions.Count; i += 3)
            {
                float x = Positions[i], y = Positions[i + 1], z = Positions[i + 2];
                float d = x * x + y * y;
                if (d > r2) r2 = d;
                if (x < _minX) _minX = x;
                if (x > _maxX) _maxX = x;
                if (y < _minY) _minY = y;
                if (y > _maxY) _maxY = y;
                if (z < _minZ) _minZ = z;
                if (z > _maxZ) _maxZ = z;
            }
            _radius = MathF.Sqrt(r2);
        }

        /// <summary>
        /// Appends another mesh, scaled uniformly, turned about the Z axis and then moved. Handy for
        /// composing previews (a pilot bust in a cockpit, modules on a boss).
        /// </summary>
        public void Append(MeshData other, float x = 0f, float y = 0f, float z = 0f, float scale = 1f, float turnDegrees = 0f)
        {
            if (other == null) return;
            int baseVertex = VertexCount;
            float a = turnDegrees * (MathF.PI / 180f);
            float c = MathF.Cos(a), s = MathF.Sin(a);
            for (int i = 0; i + 2 < other.Positions.Count; i += 3)
            {
                float px = other.Positions[i] * scale, py = other.Positions[i + 1] * scale, pz = other.Positions[i + 2] * scale;
                Positions.Add(px * c - py * s + x);
                Positions.Add(px * s + py * c + y);
                Positions.Add(pz + z);
                float nx = other.Normals[i], ny = other.Normals[i + 1];
                Normals.Add(nx * c - ny * s);
                Normals.Add(nx * s + ny * c);
                Normals.Add(other.Normals[i + 2]);
            }
            Colours.AddRange(other.Colours);
            for (int i = 0; i < other.Indices.Count; i++) Indices.Add(other.Indices[i] + baseVertex);
            InvalidateBounds();
        }

        /// <summary>
        /// A stable 64-bit FNV-1a hash of the whole mesh (bit patterns of every position, normal, colour
        /// and index). Two builds of the same model must return the same value.
        /// </summary>
        public ulong ContentHash()
        {
            unchecked
            {
                ulong h = 14695981039346656037UL;
                void Mix(uint v)
                {
                    for (int k = 0; k < 4; k++)
                    {
                        h ^= (byte)(v >> (k * 8));
                        h *= 1099511628211UL;
                    }
                }
                Mix((uint)Positions.Count);
                for (int i = 0; i < Positions.Count; i++) Mix((uint)BitConverter.SingleToInt32Bits(Positions[i]));
                for (int i = 0; i < Normals.Count; i++) Mix((uint)BitConverter.SingleToInt32Bits(Normals[i]));
                for (int i = 0; i < Colours.Count; i++) Mix(Colours[i]);
                Mix((uint)Indices.Count);
                for (int i = 0; i < Indices.Count; i++) Mix((uint)Indices[i]);
                return h;
            }
        }

        /// <summary>A hash of the rounded vertex positions only (used to tell silhouettes apart).</summary>
        public ulong PositionHash()
        {
            unchecked
            {
                ulong h = 14695981039346656037UL;
                for (int i = 0; i < Positions.Count; i++)
                {
                    int q = (int)MathF.Round(Positions[i] * 1000f);
                    for (int k = 0; k < 4; k++)
                    {
                        h ^= (byte)(q >> (k * 8));
                        h *= 1099511628211UL;
                    }
                }
                return h;
            }
        }
    }

    /// <summary>An attachment point on a model: a position in the model's own space and a uniform scale.</summary>
    public struct Mount
    {
        public float X, Y, Z, Scale;

        public Mount(float x, float y, float z, float scale)
        {
            X = x; Y = y; Z = z; Scale = scale;
        }
    }
}
