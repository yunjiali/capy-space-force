using System;
using System.Collections.Generic;

namespace CapybaraZenForce.Sim.Procedural
{
    /// <summary>How the end of a lofted shape is closed.</summary>
    public enum Cap
    {
        /// <summary>Left open (the end is hidden inside another part).</summary>
        None,
        /// <summary>A flat lid with a hard edge.</summary>
        Flat,
        /// <summary>A flat lid that shares its rim vertices, so the edge shades softly.</summary>
        Soft,
        /// <summary>A dome.</summary>
        Round,
        /// <summary>A smooth point.</summary>
        Point
    }

    /// <summary>
    /// One cross-section of a loft: a superellipse (or rounded rectangle) centred on <see cref="C"/>
    /// with half-extents <see cref="W"/> and <see cref="H"/> along the loft's two frame axes.
    /// </summary>
    public struct Sec
    {
        public V3 C;
        public float W, H;
        /// <summary>Half-extent on the negative side of the second axis (−1 = same as <see cref="H"/>).</summary>
        public float HB;
        /// <summary>Superellipse exponent: 2 = ellipse, 3–5 = increasingly boxy.</summary>
        public float Exp;
        /// <summary>Corner radius; when ≥ 0 the section is a true rounded rectangle instead of a superellipse.</summary>
        public float Corner;
        public uint Col;
        public bool HasCol;
        /// <summary>Starts a new smoothing group here (a hard edge around the section).</summary>
        public bool Crease;

        public Sec(float x, float y, float z, float w, float h, float exp = 2f)
        {
            C = new V3(x, y, z); W = w; H = h; HB = -1f; Exp = exp; Corner = -1f; Col = 0u; HasCol = false; Crease = false;
        }

        public Sec Bottom(float hb) { Sec s = this; s.HB = hb; return s; }
        public Sec Paint(uint colour) { Sec s = this; s.Col = colour; s.HasCol = true; return s; }
        public Sec Hard() { Sec s = this; s.Crease = true; return s; }
        public Sec Rounded(float corner) { Sec s = this; s.Corner = corner; return s; }
    }

    /// <summary>
    /// Builds a <see cref="MeshData"/> from smooth toy-like primitives. Everything funnels through a
    /// handful of low-level operations (add a vertex through the transform stack, add a triangle,
    /// then compute smooth or faceted normals for the range just emitted), so every primitive gets
    /// correct outward normals and winding even under mirroring.
    /// </summary>
    public sealed class MeshBuilder
    {
        private readonly List<float> _pos = new List<float>(6144);
        private readonly List<float> _nrm = new List<float>(6144);
        private readonly List<uint> _col = new List<uint>(2048);
        private readonly List<int> _idx = new List<int>(8192);
        private readonly List<Xf> _stack = new List<Xf>();
        private Xf _m = Xf.Identity;
        private bool _flip;

        /// <summary>Colour given to new vertices (0xAARRGGBB, A = emission mask).</summary>
        public uint Colour = 0x00FFFFFF;

        /// <summary>Level of detail: scales every segment count (1 = authored detail).</summary>
        public float Lod = 1f;

        public int VertexCount => _col.Count;
        public int IndexCount => _idx.Count;
        public int TriangleCount => _idx.Count / 3;

        // =========================================================================================
        //  Transform stack
        // =========================================================================================

        /// <summary>Pops the transform when disposed: <c>using (b.At(x, y, z)) { … }</c>.</summary>
        public struct Scope : IDisposable
        {
            private readonly MeshBuilder _b;
            internal Scope(MeshBuilder b) { _b = b; }
            public void Dispose() { _b.Pop(); }
        }

        public MeshBuilder Push() { _stack.Add(_m); return this; }

        public MeshBuilder Pop()
        {
            _m = _stack[_stack.Count - 1];
            _stack.RemoveAt(_stack.Count - 1);
            _flip = _m.Determinant < 0f;
            return this;
        }

        public Scope Sub() { Push(); return new Scope(this); }
        public Scope At(float x, float y, float z) { Push(); Move(x, y, z); return new Scope(this); }
        public Scope At(float x, float y, float z, float turnZ) { Push(); Move(x, y, z); RotZ(turnZ); return new Scope(this); }

        private MeshBuilder Apply(Xf local)
        {
            _m = Xf.Mul(_m, local);
            _flip = _m.Determinant < 0f;
            return this;
        }

        public MeshBuilder Move(float x, float y, float z) => Apply(Xf.Translation(x, y, z));
        public MeshBuilder RotX(float degrees) => Apply(Xf.RotationX(degrees));
        public MeshBuilder RotY(float degrees) => Apply(Xf.RotationY(degrees));
        public MeshBuilder RotZ(float degrees) => Apply(Xf.RotationZ(degrees));
        public MeshBuilder Scale(float s) => Apply(Xf.Scaling(s, s, s));
        public MeshBuilder Scale(float x, float y, float z) => Apply(Xf.Scaling(x, y, z));

        /// <summary>Runs <paramref name="build"/> twice: as authored, and mirrored across the local YZ plane.</summary>
        public void Sym(Action build)
        {
            build();
            Push();
            Scale(-1f, 1f, 1f);
            build();
            Pop();
        }

        /// <summary>Runs <paramref name="build"/> <paramref name="count"/> times, turned evenly about the local Z axis.</summary>
        public void Radial(int count, Action<int> build, float startDegrees = 0f, float arcDegrees = 360f)
        {
            for (int i = 0; i < count; i++)
            {
                Push();
                RotZ(startDegrees + arcDegrees * i / count);
                build(i);
                Pop();
            }
        }

        // =========================================================================================
        //  Low-level emission
        // =========================================================================================

        public int V(float x, float y, float z) => V(new V3(x, y, z), Colour);
        public int V(V3 p) => V(p, Colour);

        public int V(V3 p, uint colour)
        {
            V3 w = _m.Apply(p);
            _pos.Add(w.X); _pos.Add(w.Y); _pos.Add(w.Z);
            _nrm.Add(0f); _nrm.Add(0f); _nrm.Add(1f);
            _col.Add(colour);
            return _col.Count - 1;
        }

        private V3 P(int i) => new V3(_pos[i * 3], _pos[i * 3 + 1], _pos[i * 3 + 2]);

        /// <summary>Adds a triangle (counter-clockwise seen from outside, in local space). Degenerate triangles are dropped.</summary>
        public void Tri(int a, int b, int c)
        {
            if (a == b || b == c || a == c) return;
            V3 pa = P(a), n = V3.Cross(P(b) - pa, P(c) - pa);
            if (n.LengthSquared < 1e-18f) return;
            if (_flip) { int t = b; b = c; c = t; }
            _idx.Add(a); _idx.Add(b); _idx.Add(c);
        }

        public void Quad(int a, int b, int c, int d)
        {
            Tri(a, b, c);
            Tri(a, c, d);
        }

        /// <summary>Area-weighted smooth normals for every vertex ≥ <paramref name="v0"/>, using the triangles from index <paramref name="i0"/>.</summary>
        public void Smooth(int v0, int i0)
        {
            for (int i = v0 * 3; i < _nrm.Count; i++) _nrm[i] = 0f;
            for (int i = i0; i + 2 < _idx.Count; i += 3)
            {
                int a = _idx[i], b = _idx[i + 1], c = _idx[i + 2];
                V3 pa = P(a), n = V3.Cross(P(b) - pa, P(c) - pa);
                if (a >= v0) { _nrm[a * 3] += n.X; _nrm[a * 3 + 1] += n.Y; _nrm[a * 3 + 2] += n.Z; }
                if (b >= v0) { _nrm[b * 3] += n.X; _nrm[b * 3 + 1] += n.Y; _nrm[b * 3 + 2] += n.Z; }
                if (c >= v0) { _nrm[c * 3] += n.X; _nrm[c * 3 + 1] += n.Y; _nrm[c * 3 + 2] += n.Z; }
            }
            for (int v = v0; v < _col.Count; v++)
            {
                V3 n = new V3(_nrm[v * 3], _nrm[v * 3 + 1], _nrm[v * 3 + 2]).Normalised();
                _nrm[v * 3] = n.X; _nrm[v * 3 + 1] = n.Y; _nrm[v * 3 + 2] = n.Z;
            }
        }

        /// <summary>
        /// Turns everything emitted since the marks into flat-shaded facets (one set of vertices per
        /// triangle). The range must be the tail of the mesh.
        /// </summary>
        public void Facet(int v0, int i0)
        {
            int tris = (_idx.Count - i0) / 3;
            if (tris <= 0) return;
            float[] p = new float[tris * 9];
            uint[] c = new uint[tris * 3];
            for (int t = 0; t < tris; t++)
            {
                for (int k = 0; k < 3; k++)
                {
                    int v = _idx[i0 + t * 3 + k];
                    p[t * 9 + k * 3] = _pos[v * 3]; p[t * 9 + k * 3 + 1] = _pos[v * 3 + 1]; p[t * 9 + k * 3 + 2] = _pos[v * 3 + 2];
                    c[t * 3 + k] = _col[v];
                }
            }
            _pos.RemoveRange(v0 * 3, _pos.Count - v0 * 3);
            _nrm.RemoveRange(v0 * 3, _nrm.Count - v0 * 3);
            _col.RemoveRange(v0, _col.Count - v0);
            _idx.RemoveRange(i0, _idx.Count - i0);
            for (int t = 0; t < tris; t++)
            {
                V3 a = new V3(p[t * 9], p[t * 9 + 1], p[t * 9 + 2]);
                V3 b = new V3(p[t * 9 + 3], p[t * 9 + 4], p[t * 9 + 5]);
                V3 cc = new V3(p[t * 9 + 6], p[t * 9 + 7], p[t * 9 + 8]);
                V3 n = V3.Cross(b - a, cc - a).Normalised();
                int first = _col.Count;
                for (int k = 0; k < 3; k++)
                {
                    _pos.Add(p[t * 9 + k * 3]); _pos.Add(p[t * 9 + k * 3 + 1]); _pos.Add(p[t * 9 + k * 3 + 2]);
                    _nrm.Add(n.X); _nrm.Add(n.Y); _nrm.Add(n.Z);
                    _col.Add(c[t * 3 + k]);
                }
                _idx.Add(first); _idx.Add(first + 1); _idx.Add(first + 2);
            }
        }

        /// <summary>Runs <paramref name="build"/> and flat-shades whatever it emitted (gems, rocks, paper).</summary>
        public void Faceted(Action build)
        {
            int v0 = VertexCount, i0 = IndexCount;
            build();
            Facet(v0, i0);
        }

        /// <summary>Scales a segment count by the level of detail.</summary>
        public int Seg(int n, int min = 4)
        {
            int s = (int)MathF.Round(n * Lod);
            return s < min ? min : s;
        }

        // =========================================================================================
        //  The ring engine: every smooth primitive is a stack of rings
        // =========================================================================================

        private struct Ring
        {
            public V3 C, U, V;
            public float W, H, HB, Exp, Corner;
            public uint Col;
            public bool Pole, Crease;
        }

        private readonly List<Ring> _rings = new List<Ring>();
        private readonly List<Ring> _work = new List<Ring>();
        private readonly List<int> _ringStartIn = new List<int>();
        private readonly List<int> _ringStartOut = new List<int>();

        private bool _fade;
        private uint _fadeTo;

        /// <summary>
        /// One-shot colour gradient: the next ring-built primitive (loft, ellipsoid, tube, blade, wing,
        /// lathe, cylinder) blends from <see cref="Colour"/> at its first ring to <paramref name="end"/> at its last.
        /// </summary>
        public MeshBuilder Gradient(uint end) { _fade = true; _fadeTo = end; return this; }

        private void RingsBegin() { _rings.Clear(); }

        private void RingAdd(V3 c, V3 u, V3 v, float w, float h, float hb, float exp, float corner, uint col, bool crease)
        {
            Ring r;
            r.C = c; r.U = u; r.V = v; r.W = w; r.H = h; r.HB = hb < 0f ? h : hb; r.Exp = exp; r.Corner = corner; r.Col = col; r.Crease = crease;
            r.Pole = w <= 1e-6f && h <= 1e-6f && r.HB <= 1e-6f;
            _rings.Add(r);
        }

        private static Ring CapRing(Ring src, V3 axis, float length, float angle)
        {
            float c = MathF.Cos(angle), s = MathF.Sin(angle);
            Ring r = src;
            r.C = src.C + axis * (length * s);
            r.W = src.W * c; r.H = src.H * c; r.HB = src.HB * c;
            if (r.Corner >= 0f) r.Corner = src.Corner * c;
            r.Crease = false;
            return r;
        }

        private static Ring PoleRing(Ring src, V3 axis, float length)
        {
            Ring r = src;
            r.C = src.C + axis * length;
            r.W = r.H = r.HB = 0f;
            r.Pole = true; r.Crease = false;
            return r;
        }

        private void RingsBuild(int n, Cap capA, Cap capB, float roundA, float roundB)
        {
            int count = _rings.Count;
            bool fade = _fade;
            _fade = false;
            if (count < 2) return;
            if (fade)
            {
                for (int i = 0; i < count; i++)
                {
                    Ring g = _rings[i];
                    g.Col = Tint.Mix(g.Col, _fadeTo, (float)i / (count - 1));
                    _rings[i] = g;
                }
            }
            bool corner = false;
            for (int i = 0; i < count; i++) if (_rings[i].Corner >= 0f && !_rings[i].Pole) corner = true;
            if (corner) n = ((n + 3) / 4) * 4;
            if (n < 3) n = 3;
            float phase = corner ? 0.5f : 0f;

            // Ring vertices run counter-clockwise when seen from the direction of travel.
            V3 travel = _rings[1].C - _rings[0].C;
            for (int i = 2; i < count && travel.LengthSquared < 1e-12f; i++) travel = _rings[i].C - _rings[0].C;
            float sign = V3.Dot(V3.Cross(_rings[0].U, _rings[0].V), travel) >= 0f ? 1f : -1f;

            int capRings = Lod >= 0.7f ? 2 : 1;
            _work.Clear();
            Ring first = _rings[0], last = _rings[count - 1];
            if (!first.Pole && (capA == Cap.Round || capA == Cap.Point))
            {
                V3 axis = (first.C - _rings[1].C).Normalised();
                float len = roundA * MathF.Min(first.W, (first.H + first.HB) * 0.5f);
                _work.Add(PoleRing(first, axis, len));
                if (capA == Cap.Round)
                    for (int k = capRings; k >= 1; k--) _work.Add(CapRing(first, axis, len, MathF.PI * 0.5f * k / (capRings + 1)));
            }
            for (int i = 0; i < count; i++) _work.Add(_rings[i]);
            if (!last.Pole && (capB == Cap.Round || capB == Cap.Point))
            {
                V3 axis = (last.C - _rings[count - 2].C).Normalised();
                float len = roundB * MathF.Min(last.W, (last.H + last.HB) * 0.5f);
                if (capB == Cap.Round)
                    for (int k = 1; k <= capRings; k++) _work.Add(CapRing(last, axis, len, MathF.PI * 0.5f * k / (capRings + 1)));
                _work.Add(PoleRing(last, axis, len));
            }

            int v0 = VertexCount, i0 = IndexCount;
            uint keep = Colour;
            _ringStartIn.Clear(); _ringStartOut.Clear();
            int total = _work.Count;
            for (int i = 0; i < total; i++)
            {
                Ring r = _work[i];
                int start = EmitRing(r, n, sign, phase);
                _ringStartIn.Add(start);
                if (r.Crease && !r.Pole && i > 0 && i < total - 1) start = EmitRing(r, n, sign, phase);
                _ringStartOut.Add(start);
            }
            Colour = keep;

            for (int i = 0; i + 1 < total; i++)
            {
                Ring a = _work[i], b = _work[i + 1];
                int sa = _ringStartOut[i], sb = _ringStartIn[i + 1];
                if (a.Pole && b.Pole) continue;
                for (int j = 0; j < n; j++)
                {
                    int j1 = (j + 1) % n;
                    if (a.Pole) Tri(sb + j1, sb + j, sa);
                    else if (b.Pole) Tri(sa + j, sa + j1, sb);
                    else Quad(sa + j, sa + j1, sb + j1, sb + j);
                }
            }

            // Lids.
            Ring ra = _work[0], rb = _work[total - 1];
            if (!ra.Pole && (capA == Cap.Flat || capA == Cap.Soft))
            {
                int s = capA == Cap.Flat ? EmitRing(ra, n, sign, phase) : _ringStartIn[0];
                int c = V(ra.C, ra.Col);
                for (int j = 0; j < n; j++) Tri(s + (j + 1) % n, s + j, c);
            }
            if (!rb.Pole && (capB == Cap.Flat || capB == Cap.Soft))
            {
                int s = capB == Cap.Flat ? EmitRing(rb, n, sign, phase) : _ringStartOut[total - 1];
                int c = V(rb.C, rb.Col);
                for (int j = 0; j < n; j++) Tri(s + j, s + (j + 1) % n, c);
            }
            Smooth(v0, i0);
        }

        private int EmitRing(Ring r, int n, float sign, float phase)
        {
            if (r.Pole) return V(r.C, r.Col);
            int start = VertexCount;
            for (int j = 0; j < n; j++)
            {
                float a = sign * MathF.PI * 2f * (j + phase) / n;
                float c = MathF.Cos(a), s = MathF.Sin(a);
                float hy = s >= 0f ? r.H : r.HB;
                float px, py;
                if (r.Corner >= 0f)
                {
                    float rad = MathF.Min(r.Corner, MathF.Min(r.W, hy));
                    px = (c >= 0f ? 1f : -1f) * (r.W - rad) + rad * c;
                    py = (s >= 0f ? 1f : -1f) * (hy - rad) + rad * s;
                }
                else if (MathF.Abs(r.Exp - 2f) < 1e-4f)
                {
                    px = r.W * c; py = hy * s;
                }
                else
                {
                    float e = 2f / r.Exp;
                    px = r.W * (c >= 0f ? 1f : -1f) * MathF.Pow(MathF.Abs(c), e);
                    py = hy * (s >= 0f ? 1f : -1f) * MathF.Pow(MathF.Abs(s), e);
                }
                V(r.C + r.U * px + r.V * py, r.Col);
            }
            return start;
        }

        // =========================================================================================
        //  Lofts
        // =========================================================================================

        /// <summary>
        /// Skins a series of cross-sections. <paramref name="u"/> and <paramref name="v"/> are the
        /// directions of each section's W and H half-extents.
        /// </summary>
        public void Loft(V3 u, V3 v, int n, Cap capA, Cap capB, params Sec[] secs)
        {
            LoftRounded(u, v, n, capA, capB, 1f, 1f, secs);
        }

        public void LoftRounded(V3 u, V3 v, int n, Cap capA, Cap capB, float roundA, float roundB, params Sec[] secs)
        {
            RingsBegin();
            for (int i = 0; i < secs.Length; i++)
            {
                Sec s = secs[i];
                RingAdd(s.C, u, v, s.W, s.H, s.HB, s.Exp, s.Corner, s.HasCol ? s.Col : Colour, s.Crease);
            }
            RingsBuild(Seg(n), capA, capB, roundA, roundB);
        }

        /// <summary>Loft along Y: W is the half-width (X), H the half-height (Z). Fuselages, heads, snouts.</summary>
        public void LoftY(int n, Cap capA, Cap capB, params Sec[] secs) => Loft(V3.UnitX, V3.UnitZ, n, capA, capB, secs);

        /// <summary>Loft along Z: W is the half-width (X), H the half-depth (Y). Bodies, towers, hats.</summary>
        public void LoftZ(int n, Cap capA, Cap capB, params Sec[] secs) => Loft(V3.UnitX, V3.UnitY, n, capA, capB, secs);

        /// <summary>Loft along X: W is the half-chord (Y), H the half-thickness (Z). Wings, arms.</summary>
        public void LoftX(int n, Cap capA, Cap capB, params Sec[] secs) => Loft(V3.UnitY, V3.UnitZ, n, capA, capB, secs);

        // =========================================================================================
        //  Round primitives
        // =========================================================================================

        /// <summary>
        /// An ellipsoid (or a slice of one between two latitudes) with its poles on <paramref name="axis"/>.
        /// </summary>
        public void Ellipsoid(float x, float y, float z, float rx, float ry, float rz, int seg = 12, int rings = 8, char axis = 'Z',
            float lat0 = -90f, float lat1 = 90f, Cap cap0 = Cap.Flat, Cap cap1 = Cap.Flat, float expRing = 2f, float expProfile = 2f)
        {
            V3 u, v, w;
            float ru, rv, rw;
            if (axis == 'X') { u = V3.UnitY; v = V3.UnitZ; w = V3.UnitX; ru = ry; rv = rz; rw = rx; }
            else if (axis == 'Y') { u = V3.UnitZ; v = V3.UnitX; w = V3.UnitY; ru = rz; rv = rx; rw = ry; }
            else { u = V3.UnitX; v = V3.UnitY; w = V3.UnitZ; ru = rx; rv = ry; rw = rz; }
            V3 c = new V3(x, y, z);
            rings = Seg(rings, 2);
            RingsBegin();
            float e = 2f / expProfile;
            for (int i = 0; i <= rings; i++)
            {
                float lat = (lat0 + (lat1 - lat0) * i / rings) * (MathF.PI / 180f);
                float cs = MathF.Cos(lat), sn = MathF.Sin(lat);
                if (cs < 1e-5f) cs = 0f;
                float k = MathF.Pow(cs, e), h = (sn >= 0f ? 1f : -1f) * MathF.Pow(MathF.Abs(sn), e);
                RingAdd(c + w * (rw * h), u, v, ru * k, rv * k, -1f, expRing, -1f, Colour, false);
            }
            RingsBuild(Seg(seg), cap0, cap1, 1f, 1f);
        }

        public void Ball(float x, float y, float z, float r, int seg = 10, int rings = 6) => Ellipsoid(x, y, z, r, r, r, seg, rings);

        /// <summary>The upper half of an ellipsoid (towards + <paramref name="axis"/>), closed underneath unless told otherwise.</summary>
        public void Dome(float x, float y, float z, float rx, float ry, float rz, int seg = 12, int rings = 4, char axis = 'Z', Cap baseCap = Cap.Flat)
        {
            Ellipsoid(x, y, z, rx, ry, rz, seg, rings, axis, 0f, 90f, baseCap, Cap.Flat);
        }

        /// <summary>A pillowy super-ellipsoid: exponents above 2 make it boxier while staying smooth.</summary>
        public void Pillow(float x, float y, float z, float rx, float ry, float rz, float expRing = 3f, float expProfile = 2.6f, int seg = 12, int rings = 8, char axis = 'Z')
        {
            Ellipsoid(x, y, z, rx, ry, rz, seg, rings, axis, -90f, 90f, Cap.Flat, Cap.Flat, expRing, expProfile);
        }

        /// <summary>A box with rounded edges and corners; smooth shaded. <paramref name="seg"/> is the vertex count per corner.</summary>
        public void RBox(float x, float y, float z, float hx, float hy, float hz, float r, int seg = 2, int bevel = 1, char axis = 'Z')
        {
            V3 u, v, w;
            float ru, rv, rw;
            if (axis == 'X') { u = V3.UnitY; v = V3.UnitZ; w = V3.UnitX; ru = hy; rv = hz; rw = hx; }
            else if (axis == 'Y') { u = V3.UnitZ; v = V3.UnitX; w = V3.UnitY; ru = hz; rv = hx; rw = hy; }
            else { u = V3.UnitX; v = V3.UnitY; w = V3.UnitZ; ru = hx; rv = hy; rw = hz; }
            r = MathF.Min(r, MathF.Min(ru, MathF.Min(rv, rw)));
            V3 c = new V3(x, y, z);
            if (Lod < 0.7f) bevel = 1;
            RingsBegin();
            for (int side = 0; side < 2; side++)
            {
                for (int i = 0; i <= bevel; i++)
                {
                    int k = side == 0 ? i : bevel - i;
                    float a = MathF.PI * 0.5f * k / bevel;
                    float inset = r * (1f - MathF.Sin(a)), drop = r * (1f - MathF.Cos(a));
                    float off = side == 0 ? -rw + drop : rw - drop;
                    RingAdd(c + w * off, u, v, ru - inset, rv - inset, -1f, 2f, MathF.Max(r * MathF.Sin(a), r * 0.08f), Colour, false);
                }
            }
            int n = 4 * (Lod < 0.7f ? Math.Max(1, seg - 1) : seg);
            RingsBuild(n, Cap.Soft, Cap.Soft, 1f, 1f);
        }

        /// <summary>A hard-edged box.</summary>
        public void Box(float x, float y, float z, float hx, float hy, float hz)
        {
            int v0 = VertexCount, i0 = IndexCount;
            for (int f = 0; f < 6; f++)
            {
                V3 n = f == 0 ? V3.UnitX : f == 1 ? -V3.UnitX : f == 2 ? V3.UnitY : f == 3 ? -V3.UnitY : f == 4 ? V3.UnitZ : -V3.UnitZ;
                V3 t = MathF.Abs(n.Z) > 0.5f ? V3.UnitX : V3.UnitZ;
                V3 bt = V3.Cross(n, t);
                V3 h = new V3(hx, hy, hz);
                float hn = MathF.Abs(n.X) * hx + MathF.Abs(n.Y) * hy + MathF.Abs(n.Z) * hz;
                float ht = MathF.Abs(t.X) * hx + MathF.Abs(t.Y) * hy + MathF.Abs(t.Z) * hz;
                float hb = MathF.Abs(bt.X) * h.X + MathF.Abs(bt.Y) * h.Y + MathF.Abs(bt.Z) * h.Z;
                V3 c = new V3(x, y, z) + n * hn;
                int a = V(c - t * ht - bt * hb), b = V(c + t * ht - bt * hb), d = V(c + t * ht + bt * hb), e = V(c - t * ht + bt * hb);
                Quad(a, b, d, e);
            }
            Smooth(v0, i0);
        }

        /// <summary>A cylinder / cone frustum between two points with smooth sides.</summary>
        public void Cyl(V3 a, V3 b, float ra, float rb, int seg = 10, Cap capA = Cap.Flat, Cap capB = Cap.Flat)
        {
            V3 axis = b - a;
            if (axis.LengthSquared < 1e-12f) return;
            V3 u = axis.Perpendicular();
            V3 v = V3.Cross(axis.Normalised(), u);
            RingsBegin();
            RingAdd(a, u, v, ra, ra, -1f, 2f, -1f, Colour, false);
            RingAdd(b, u, v, rb, rb, -1f, 2f, -1f, Colour, false);
            RingsBuild(Seg(seg), capA, capB, 1f, 1f);
        }

        public void Cyl(float x0, float y0, float z0, float x1, float y1, float z1, float r, int seg = 10)
            => Cyl(new V3(x0, y0, z0), new V3(x1, y1, z1), r, r, seg);

        /// <summary>A limb: a cylinder with domed ends (the radii may differ).</summary>
        public void Capsule(V3 a, V3 b, float ra, float rb, int seg = 8) => Cyl(a, b, ra, rb, seg, Cap.Round, Cap.Round);

        public void Capsule(float x0, float y0, float z0, float x1, float y1, float z1, float r, int seg = 8)
            => Cyl(new V3(x0, y0, z0), new V3(x1, y1, z1), r, r, seg, Cap.Round, Cap.Round);

        public void Cone(V3 baseCentre, V3 tip, float r, int seg = 10, Cap baseCap = Cap.Flat) => Cyl(baseCentre, tip, r, 0f, seg, baseCap, Cap.None);

        /// <summary>
        /// A surface of revolution about the line from <paramref name="origin"/> along <paramref name="axis"/>.
        /// <paramref name="tr"/> holds (distance along the axis, radius) pairs; a radius of 0 makes a pole
        /// and repeating a pair makes a hard edge.
        /// </summary>
        public void Lathe(V3 origin, V3 axis, int seg, Cap capA, Cap capB, params float[] tr)
        {
            V3 w = axis.Normalised();
            V3 u = w.Perpendicular();
            V3 v = V3.Cross(w, u);
            RingsBegin();
            int n = tr.Length / 2;
            for (int i = 0; i < n; i++)
            {
                float t = tr[i * 2], r = tr[i * 2 + 1];
                bool dup = i + 1 < n && MathF.Abs(tr[i * 2 + 2] - t) < 1e-6f && MathF.Abs(tr[i * 2 + 3] - r) < 1e-6f;
                RingAdd(origin + w * t, u, v, r, r, -1f, 2f, -1f, Colour, dup);
                if (dup) i++;
            }
            RingsBuild(Seg(seg), capA, capB, 1f, 1f);
        }

        /// <summary>Lathe about the vertical axis through (x, y): pairs of (height, radius).</summary>
        public void LatheZ(float x, float y, int seg, Cap capA, Cap capB, params float[] zr) => Lathe(new V3(x, y, 0f), V3.UnitZ, seg, capA, capB, zr);

        /// <summary>Lathe about the forward axis through (x, z): pairs of (y, radius).</summary>
        public void LatheY(float x, float z, int seg, Cap capA, Cap capB, params float[] yr) => Lathe(new V3(x, 0f, z), V3.UnitY, seg, capA, capB, yr);

        /// <summary>A swept tube through <paramref name="pts"/> with per-point radii (parallel-transport frames).</summary>
        public void Tube(IList<V3> pts, IList<float> radii, int seg = 8, Cap capA = Cap.Round, Cap capB = Cap.Round, int smooth = 0, float flatten = 1f)
        {
            if (pts.Count < 2) return;
            IList<V3> p = pts;
            IList<float> r = radii;
            if (smooth > 0 && pts.Count > 2)
            {
                int sub = Lod < 0.7f ? Math.Max(1, smooth - 1) : smooth;
                List<V3> np = new List<V3>();
                List<float> nr = new List<float>();
                for (int i = 0; i + 1 < pts.Count; i++)
                {
                    V3 p0 = pts[Math.Max(i - 1, 0)], p1 = pts[i], p2 = pts[i + 1], p3 = pts[Math.Min(i + 2, pts.Count - 1)];
                    for (int k = 0; k < sub; k++)
                    {
                        float t = (float)k / sub, t2 = t * t, t3 = t2 * t;
                        V3 q = (p1 * 2f + (p2 - p0) * t + (p0 * 2f - p1 * 5f + p2 * 4f - p3) * t2 + (p1 * 3f - p0 - p2 * 3f + p3) * t3) * 0.5f;
                        np.Add(q);
                        nr.Add(radii[i] + (radii[i + 1] - radii[i]) * t);
                    }
                }
                np.Add(pts[pts.Count - 1]);
                nr.Add(radii[pts.Count - 1]);
                p = np; r = nr;
            }
            RingsBegin();
            V3 u = V3.Zero;
            for (int i = 0; i < p.Count; i++)
            {
                V3 t = (p[Math.Min(i + 1, p.Count - 1)] - p[Math.Max(i - 1, 0)]).Normalised();
                if (i == 0) u = t.Perpendicular();
                else
                {
                    u = u - t * V3.Dot(u, t);
                    u = u.LengthSquared < 1e-10f ? t.Perpendicular() : u.Normalised();
                }
                V3 v = V3.Cross(t, u);
                RingAdd(p[i], u, v, r[i], r[i] * flatten, -1f, 2f, -1f, Colour, false);
            }
            RingsBuild(Seg(seg), capA, capB, 1f, 1f);
        }

        /// <summary>A tube whose radius tapers linearly from <paramref name="r0"/> to <paramref name="r1"/>.</summary>
        public void Tube(IList<V3> pts, float r0, float r1, int seg = 8, Cap capA = Cap.Round, Cap capB = Cap.Round, int smooth = 0, float flatten = 1f)
        {
            float[] r = new float[pts.Count];
            for (int i = 0; i < r.Length; i++) r[i] = r0 + (r1 - r0) * (pts.Count > 1 ? (float)i / (pts.Count - 1) : 0f);
            Tube(pts, r, seg, capA, capB, smooth, flatten);
        }

        /// <summary>A torus around <paramref name="axis"/>; <paramref name="rAxial"/> flattens or stretches the tube along that axis.</summary>
        public void Torus(float x, float y, float z, float major, float minor, int seg = 16, int tubeSeg = 6, char axis = 'Z', float rAxial = -1f)
        {
            V3 u, v, w;
            if (axis == 'X') { u = V3.UnitY; v = V3.UnitZ; w = V3.UnitX; }
            else if (axis == 'Y') { u = V3.UnitZ; v = V3.UnitX; w = V3.UnitY; }
            else { u = V3.UnitX; v = V3.UnitY; w = V3.UnitZ; }
            if (rAxial < 0f) rAxial = minor;
            seg = Seg(seg, 6); tubeSeg = Seg(tubeSeg, 4);
            V3 c = new V3(x, y, z);
            int v0 = VertexCount, i0 = IndexCount;
            for (int i = 0; i < seg; i++)
            {
                float a = MathF.PI * 2f * i / seg;
                V3 radial = u * MathF.Cos(a) + v * MathF.Sin(a);
                for (int j = 0; j < tubeSeg; j++)
                {
                    float b = MathF.PI * 2f * j / tubeSeg;
                    V(c + radial * (major + minor * MathF.Cos(b)) + w * (rAxial * MathF.Sin(b)));
                }
            }
            for (int i = 0; i < seg; i++)
            {
                int i1 = (i + 1) % seg;
                for (int j = 0; j < tubeSeg; j++)
                {
                    int j1 = (j + 1) % tubeSeg;
                    Quad(v0 + i * tubeSeg + j, v0 + i1 * tubeSeg + j, v0 + i1 * tubeSeg + j1, v0 + i * tubeSeg + j1);
                }
            }
            Smooth(v0, i0);
        }

        /// <summary>
        /// A tapered wing / fin through stations of (x, y, z, half-chord, half-thickness). The chord
        /// runs along Y; the thickness is perpendicular to the span and the chord.
        /// </summary>
        public void Wing(int n, Cap root, Cap tip, float exp, params float[] st)
        {
            int count = st.Length / 5;
            if (count < 2) return;
            V3 span = new V3(st[(count - 1) * 5] - st[0], st[(count - 1) * 5 + 1] - st[1], st[(count - 1) * 5 + 2] - st[2]);
            V3 u = V3.UnitY;
            V3 v = V3.Cross(span, u);
            if (v.LengthSquared < 1e-10f) { u = V3.UnitX; v = V3.Cross(span, u); }
            v = v.Normalised();
            RingsBegin();
            for (int i = 0; i < count; i++)
                RingAdd(new V3(st[i * 5], st[i * 5 + 1], st[i * 5 + 2]), u, v, st[i * 5 + 3], st[i * 5 + 4], -1f, exp, -1f, Colour, false);
            RingsBuild(Seg(n), root, tip, 1f, 0.5f);
        }

        /// <summary>
        /// A leaf, petal, feather or flame: a thin blade from <paramref name="a"/> to <paramref name="b"/>
        /// whose flat side faces <paramref name="up"/>.
        /// </summary>
        public void Blade(V3 a, V3 b, V3 up, float width, float thickness, int stations = 4, int seg = 6, float fullness = 0.75f, float curl = 0f)
        {
            V3 axis = b - a;
            float len = axis.Length;
            if (len < 1e-6f) return;
            V3 t = axis * (1f / len);
            V3 side = V3.Cross(up, t);
            if (side.LengthSquared < 1e-10f) side = t.Perpendicular();
            side = side.Normalised();
            V3 nrm = V3.Cross(t, side);
            stations = Seg(stations, 2);
            RingsBegin();
            RingAdd(a, side, nrm, 0f, 0f, 0f, 2f, -1f, Colour, false);
            for (int i = 1; i < stations; i++)
            {
                float s = (float)i / stations;
                float w = width * 0.5f * MathF.Pow(MathF.Sin(MathF.PI * MathF.Pow(s, fullness)), 0.8f);
                float lift = curl * len * MathF.Sin(MathF.PI * s * 0.5f) * s;
                RingAdd(a + t * (len * s) + nrm * lift, side, nrm, w, MathF.Max(thickness * 0.5f * MathF.Sin(MathF.PI * MathF.Sqrt(s)) + thickness * 0.15f, 0.001f), -1f, 2f, -1f, Colour, false);
            }
            RingAdd(b + nrm * (curl * len), side, nrm, 0f, 0f, 0f, 2f, -1f, Colour, false);
            RingsBuild(Seg(seg), Cap.None, Cap.None, 1f, 1f);
        }

        /// <summary>A faceted crystal / spike from a base point to a tip.</summary>
        public void Spike(V3 basePoint, V3 tip, float r, int sides = 5, float shoulder = 0.3f, float baseScale = 0.7f)
        {
            V3 axis = tip - basePoint;
            if (axis.LengthSquared < 1e-12f) return;
            V3 u = axis.Perpendicular();
            V3 v = V3.Cross(axis.Normalised(), u);
            int v0 = VertexCount, i0 = IndexCount;
            RingsBegin();
            RingAdd(basePoint, u, v, r * baseScale, r * baseScale, -1f, 2f, -1f, Colour, false);
            RingAdd(basePoint + axis * shoulder, u, v, r, r, -1f, 2f, -1f, Colour, false);
            RingAdd(tip, u, v, 0f, 0f, 0f, 2f, -1f, Colour, false);
            RingsBuild(sides, Cap.Flat, Cap.None, 1f, 1f);
            Facet(v0, i0);
        }

        // =========================================================================================
        //  Extrusions
        // =========================================================================================

        /// <summary>
        /// Extrudes a 2D outline (x, y pairs) from <paramref name="z0"/> to <paramref name="z1"/>.
        /// <paramref name="inset"/> (0..1) with <paramref name="bevelZ"/> chamfers the top edge (and the
        /// bottom edge when <paramref name="bothSides"/> is set). Smooth sides suit round outlines.
        /// </summary>
        public void Extrude(float[] xy, float z0, float z1, float inset = 0f, float bevelZ = 0f, bool smoothSides = false, bool bothSides = false)
        {
            int n = xy.Length / 2;
            if (n < 3) return;
            float area = 0f, cx = 0f, cy = 0f;
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                area += xy[i * 2] * xy[j * 2 + 1] - xy[j * 2] * xy[i * 2 + 1];
                cx += xy[i * 2]; cy += xy[i * 2 + 1];
            }
            cx /= n; cy /= n;
            float[] o = xy;
            if (area < 0f)
            {
                o = new float[n * 2];
                for (int i = 0; i < n; i++) { o[i * 2] = xy[(n - 1 - i) * 2]; o[i * 2 + 1] = xy[(n - 1 - i) * 2 + 1]; }
            }
            if (z1 < z0) { float t = z0; z0 = z1; z1 = t; }
            bool bevel = inset > 0f && bevelZ > 0f;
            float zt = bevel ? z1 - bevelZ : z1, zb = bevel && bothSides ? z0 + bevelZ : z0;
            List<int> tris = Triangulate(o, n);

            // Side wall.
            int v0 = VertexCount, i0 = IndexCount;
            if (smoothSides)
            {
                int sb = VertexCount;
                for (int i = 0; i < n; i++) V(o[i * 2], o[i * 2 + 1], zb);
                int st = VertexCount;
                for (int i = 0; i < n; i++) V(o[i * 2], o[i * 2 + 1], zt);
                for (int i = 0; i < n; i++) { int j = (i + 1) % n; Quad(sb + i, sb + j, st + j, st + i); }
                Smooth(v0, i0);
            }
            else
            {
                for (int i = 0; i < n; i++)
                {
                    int j = (i + 1) % n;
                    int a = V(o[i * 2], o[i * 2 + 1], zb), b = V(o[j * 2], o[j * 2 + 1], zb), c = V(o[j * 2], o[j * 2 + 1], zt), d = V(o[i * 2], o[i * 2 + 1], zt);
                    Quad(a, b, c, d);
                }
                Smooth(v0, i0);
            }

            // Bevel bands and lids.
            for (int side = 0; side < 2; side++)
            {
                bool top = side == 0;
                bool bevelled = bevel && (top || bothSides);
                float zEdge = top ? zt : zb, zLid = top ? z1 : z0;
                float k = bevelled ? 1f - inset : 1f;
                v0 = VertexCount; i0 = IndexCount;
                if (bevelled)
                {
                    int ra = VertexCount;
                    for (int i = 0; i < n; i++) V(o[i * 2], o[i * 2 + 1], zEdge);
                    int rb = VertexCount;
                    for (int i = 0; i < n; i++) V(cx + (o[i * 2] - cx) * k, cy + (o[i * 2 + 1] - cy) * k, zLid);
                    for (int i = 0; i < n; i++)
                    {
                        int j = (i + 1) % n;
                        if (top) Quad(ra + i, ra + j, rb + j, rb + i);
                        else Quad(ra + j, ra + i, rb + i, rb + j);
                    }
                    if (smoothSides) Smooth(v0, i0); else Facet(v0, i0);
                    v0 = VertexCount; i0 = IndexCount;
                }
                int lid = VertexCount;
                for (int i = 0; i < n; i++) V(cx + (o[i * 2] - cx) * k, cy + (o[i * 2 + 1] - cy) * k, zLid);
                for (int t = 0; t + 2 < tris.Count; t += 3)
                {
                    if (top) Tri(lid + tris[t], lid + tris[t + 1], lid + tris[t + 2]);
                    else Tri(lid + tris[t], lid + tris[t + 2], lid + tris[t + 1]);
                }
                Smooth(v0, i0);
            }
        }

        /// <summary>Ear-clipping triangulation of a counter-clockwise simple polygon.</summary>
        private static List<int> Triangulate(float[] p, int n)
        {
            List<int> result = new List<int>((n - 2) * 3);
            List<int> rem = new List<int>(n);
            for (int i = 0; i < n; i++) rem.Add(i);
            int guard = n * n + 8;
            while (rem.Count > 3 && guard-- > 0)
            {
                bool clipped = false;
                for (int i = 0; i < rem.Count; i++)
                {
                    int ia = rem[(i + rem.Count - 1) % rem.Count], ib = rem[i], ic = rem[(i + 1) % rem.Count];
                    float ax = p[ia * 2], ay = p[ia * 2 + 1], bx = p[ib * 2], by = p[ib * 2 + 1], cx = p[ic * 2], cy = p[ic * 2 + 1];
                    float cross = (bx - ax) * (cy - ay) - (by - ay) * (cx - ax);
                    if (cross <= 1e-12f) continue;
                    bool inside = false;
                    for (int k = 0; k < rem.Count && !inside; k++)
                    {
                        int q = rem[k];
                        if (q == ia || q == ib || q == ic) continue;
                        float qx = p[q * 2], qy = p[q * 2 + 1];
                        float d1 = (bx - ax) * (qy - ay) - (by - ay) * (qx - ax);
                        float d2 = (cx - bx) * (qy - by) - (cy - by) * (qx - bx);
                        float d3 = (ax - cx) * (qy - cy) - (ay - cy) * (qx - cx);
                        if (d1 >= 0f && d2 >= 0f && d3 >= 0f) inside = true;
                    }
                    if (inside) continue;
                    result.Add(ia); result.Add(ib); result.Add(ic);
                    rem.RemoveAt(i);
                    clipped = true;
                    break;
                }
                if (!clipped)
                {
                    // Numerically awkward outline: clip the first corner anyway so we always terminate.
                    result.Add(rem[0]); result.Add(rem[1]); result.Add(rem[2]);
                    rem.RemoveAt(1);
                }
            }
            if (rem.Count == 3) { result.Add(rem[0]); result.Add(rem[1]); result.Add(rem[2]); }
            return result;
        }

        /// <summary>A flat-topped disc / coin with smooth rim, lying in the local XY plane.</summary>
        public void Coin(float x, float y, float z, float r, float halfThickness, int seg = 12, float inset = 0.18f)
        {
            using (At(x, y, z))
                Extrude(Shape2D.Circle(r, Seg(seg, 6)), -halfThickness, halfThickness, inset, halfThickness * 0.6f, true, true);
        }

        // =========================================================================================
        //  Post-processing
        // =========================================================================================

        /// <summary>Recolours every vertex ≥ <paramref name="v0"/> from its model-space position and current colour.</summary>
        public void Paint(int v0, Func<V3, uint, uint> painter)
        {
            for (int v = v0; v < _col.Count; v++) _col[v] = painter(P(v), _col[v]);
        }

        /// <summary>As <see cref="Paint"/>, but the painter receives positions in the current local frame.</summary>
        public void PaintLocal(int v0, Func<V3, uint, uint> painter)
        {
            Xf inv = _m.Inverse();
            for (int v = v0; v < _col.Count; v++) _col[v] = painter(inv.Apply(P(v)), _col[v]);
        }

        /// <summary>
        /// Pushes vertices in and out along the ray from <paramref name="centre"/> (local space) with
        /// smooth noise, then recomputes the normals: lumpy rocks, clouds, organic blobs.
        /// </summary>
        public void Displace(int v0, int i0, V3 centre, float amplitude, float frequency, uint seed, bool faceted = false)
        {
            V3 c = _m.Apply(centre);
            for (int v = v0; v < _col.Count; v++)
            {
                V3 d = P(v) - c;
                float len = d.Length;
                if (len < 1e-6f) continue;
                V3 dir = d * (1f / len);
                float nz = Hashing.Noise(dir.X * frequency + 11.3f, dir.Y * frequency + 5.7f, dir.Z * frequency + 2.9f, seed) - 0.5f;
                V3 q = c + d * (1f + amplitude * 2f * nz);
                _pos[v * 3] = q.X; _pos[v * 3 + 1] = q.Y; _pos[v * 3 + 2] = q.Z;
            }
            if (faceted) Facet(v0, i0); else Smooth(v0, i0);
        }

        /// <summary>The bounding box of the vertices ≥ <paramref name="v0"/> in model space.</summary>
        public void Bounds(int v0, out V3 min, out V3 max)
        {
            min = new V3(float.MaxValue, float.MaxValue, float.MaxValue);
            max = new V3(float.MinValue, float.MinValue, float.MinValue);
            if (v0 >= _col.Count) { min = max = V3.Zero; return; }
            for (int v = v0; v < _col.Count; v++)
            {
                V3 p = P(v);
                if (p.X < min.X) min.X = p.X; if (p.Y < min.Y) min.Y = p.Y; if (p.Z < min.Z) min.Z = p.Z;
                if (p.X > max.X) max.X = p.X; if (p.Y > max.Y) max.Y = p.Y; if (p.Z > max.Z) max.Z = p.Z;
            }
        }

        /// <summary>
        /// The highest point of the model so far (model-space Z) within <paramref name="radius"/> of
        /// (<paramref name="x"/>, <paramref name="y"/>), or <paramref name="fallback"/> when nothing is there.
        /// Used to seat parts on top of an existing surface.
        /// </summary>
        public float HeightAt(float x, float y, float radius, float fallback = 0f)
        {
            float r2 = radius * radius, best = float.MinValue;
            for (int i = 0; i + 2 < _pos.Count; i += 3)
            {
                float dx = _pos[i] - x, dy = _pos[i + 1] - y;
                if (dx * dx + dy * dy <= r2 && _pos[i + 2] > best) best = _pos[i + 2];
            }
            return best == float.MinValue ? fallback : best;
        }

        /// <summary>Largest distance of any vertex from the origin in the XY plane.</summary>
        public float RadiusXY()
        {
            float r2 = 0f;
            for (int i = 0; i + 2 < _pos.Count; i += 3)
            {
                float d = _pos[i] * _pos[i] + _pos[i + 1] * _pos[i + 1];
                if (d > r2) r2 = d;
            }
            return MathF.Sqrt(r2);
        }

        /// <summary>Scales the finished model uniformly so that its XY footprint radius equals <paramref name="radius"/>. Returns the factor used.</summary>
        public float FitRadius(float radius)
        {
            float r = RadiusXY();
            if (r < 1e-6f) return 1f;
            float k = radius / r;
            for (int i = 0; i < _pos.Count; i++) _pos[i] *= k;
            return k;
        }

        public void ScaleAll(float k)
        {
            for (int i = 0; i < _pos.Count; i++) _pos[i] *= k;
        }

        public void MoveAll(float x, float y, float z)
        {
            for (int i = 0; i + 2 < _pos.Count; i += 3) { _pos[i] += x; _pos[i + 1] += y; _pos[i + 2] += z; }
        }

        /// <summary>
        /// Cheap baked ambient occlusion: each vertex is darkened by nearby surface that faces it
        /// (wing roots, joints, the gaps between stacked parts). Self-lit vertices are left alone.
        /// </summary>
        public void AmbientOcclusion(float strength = 0.5f, float radiusFraction = 0.16f, float gain = 2.4f)
        {
            int n = VertexCount;
            if (n < 4 || strength <= 0f) return;
            float[] area = new float[n];
            for (int i = 0; i + 2 < _idx.Count; i += 3)
            {
                int a = _idx[i], b = _idx[i + 1], c = _idx[i + 2];
                V3 pa = P(a);
                float ar = V3.Cross(P(b) - pa, P(c) - pa).Length * (0.5f / 3f);
                area[a] += ar; area[b] += ar; area[c] += ar;
            }
            Bounds(0, out V3 min, out V3 max);
            V3 size = max - min;
            float radius = MathF.Max(size.X, MathF.Max(size.Y, size.Z)) * radiusFraction;
            if (radius < 1e-5f) return;
            float inv = 1f / radius;
            int gx = Math.Min(48, (int)(size.X * inv) + 1), gy = Math.Min(48, (int)(size.Y * inv) + 1), gz = Math.Min(48, (int)(size.Z * inv) + 1);
            int cells = gx * gy * gz;
            int[] cellOf = new int[n];
            int[] start = new int[cells + 1];
            for (int v = 0; v < n; v++)
            {
                int cx = Math.Min(gx - 1, (int)((_pos[v * 3] - min.X) * inv)), cy = Math.Min(gy - 1, (int)((_pos[v * 3 + 1] - min.Y) * inv)), cz = Math.Min(gz - 1, (int)((_pos[v * 3 + 2] - min.Z) * inv));
                int cell = (cz * gy + cy) * gx + cx;
                cellOf[v] = cell;
                start[cell + 1]++;
            }
            for (int i = 0; i < cells; i++) start[i + 1] += start[i];
            int[] fill = new int[cells];
            int[] order = new int[n];
            for (int v = 0; v < n; v++) { int cell = cellOf[v]; order[start[cell] + fill[cell]++] = v; }

            float r2 = radius * radius;
            float[] occ = new float[n];
            for (int v = 0; v < n; v++)
            {
                if ((_col[v] >> 24) >= 250u) continue;
                float px = _pos[v * 3], py = _pos[v * 3 + 1], pz = _pos[v * 3 + 2];
                float nx = _nrm[v * 3], ny = _nrm[v * 3 + 1], nz = _nrm[v * 3 + 2];
                int cx = Math.Min(gx - 1, (int)((px - min.X) * inv)), cy = Math.Min(gy - 1, (int)((py - min.Y) * inv)), cz = Math.Min(gz - 1, (int)((pz - min.Z) * inv));
                float sum = 0f;
                for (int z = Math.Max(0, cz - 1); z <= Math.Min(gz - 1, cz + 1); z++)
                    for (int y = Math.Max(0, cy - 1); y <= Math.Min(gy - 1, cy + 1); y++)
                        for (int x = Math.Max(0, cx - 1); x <= Math.Min(gx - 1, cx + 1); x++)
                        {
                            int cell = (z * gy + y) * gx + x;
                            for (int k = start[cell]; k < start[cell + 1]; k++)
                            {
                                int e = order[k];
                                float dx = _pos[e * 3] - px, dy = _pos[e * 3 + 1] - py, dz = _pos[e * 3 + 2] - pz;
                                float d2 = dx * dx + dy * dy + dz * dz;
                                if (d2 > r2 || d2 < 1e-9f) continue;
                                float id = 1f / MathF.Sqrt(d2);
                                float cosR = (nx * dx + ny * dy + nz * dz) * id;
                                if (cosR <= 0.08f) continue;
                                float cosE = -(_nrm[e * 3] * dx + _nrm[e * 3 + 1] * dy + _nrm[e * 3 + 2] * dz) * id;
                                if (cosE <= 0f) continue;
                                float fall = 1f - d2 / r2;
                                sum += area[e] * cosE * cosR * fall / (MathF.PI * d2 + area[e]);
                            }
                        }
                occ[v] = sum;
            }
            for (int v = 0; v < n; v++)
            {
                float o = occ[v] * gain;
                if (o <= 0f) continue;
                if (o > 1f) o = 1f;
                uint c = _col[v];
                float keep = 1f - strength * o * (1f - (c >> 24) / 255f);
                float r = Tint.R(c) * keep, g = Tint.G(c) * keep, b = Tint.B(c) * (keep + (1f - keep) * 0.18f);
                _col[v] = Tint.Rgb(r, g, b, (int)(c >> 24));
            }
        }

        /// <summary>Gently darkens the underside so a model sits on its own soft shadow (figurine grounding).</summary>
        public void GroundShade(float amount = 0.18f)
        {
            if (VertexCount == 0 || amount <= 0f) return;
            Bounds(0, out V3 min, out V3 max);
            float h = max.Z - min.Z;
            if (h < 1e-5f) return;
            for (int v = 0; v < _col.Count; v++)
            {
                uint c = _col[v];
                float t = (_pos[v * 3 + 2] - min.Z) / h;
                float facing = _nrm[v * 3 + 2] < 0f ? -_nrm[v * 3 + 2] : 0f;
                float k = 1f - amount * ((1f - t) * (1f - t) * 0.6f + facing * 0.4f) * (1f - (c >> 24) / 255f);
                _col[v] = Tint.Rgb(Tint.R(c) * k, Tint.G(c) * k, Tint.B(c) * (k + (1f - k) * 0.2f), (int)(c >> 24));
            }
        }

        /// <summary>Copies the result into a fresh <see cref="MeshData"/>.</summary>
        public MeshData ToMesh()
        {
            MeshData m = new MeshData(VertexCount, IndexCount);
            m.Positions.AddRange(_pos);
            m.Normals.AddRange(_nrm);
            m.Colours.AddRange(_col);
            m.Indices.AddRange(_idx);
            return m;
        }
    }
}
