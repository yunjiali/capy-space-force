using System.Collections.Generic;

namespace CapybaraZenForce.Sim
{
    /// <summary>
    /// Uniform grid over the combat field used to accelerate shot-versus-enemy and area queries.
    /// Rebuilt each step; cell lists keep their capacity so steady-state stepping does not allocate.
    /// </summary>
    public sealed class SpatialGrid
    {
        public const float CellSize = 1.6f;
        private const float MinX = -Field.HalfW - 2.5f;
        private const float MinY = -Field.HalfH - 2.5f;
        private const float MaxX = Field.HalfW + 2.5f;
        private const float MaxY = Field.HalfH + 4.5f;

        public readonly int Cols, Rows;
        private readonly List<Enemy>[] _cells;
        private readonly Dictionary<int, int> _stamps = new Dictionary<int, int>(128);

        public SpatialGrid()
        {
            Cols = MathX.CeilToInt((MaxX - MinX) / CellSize);
            Rows = MathX.CeilToInt((MaxY - MinY) / CellSize);
            _cells = new List<Enemy>[Cols * Rows];
            for (int i = 0; i < _cells.Length; i++) _cells[i] = new List<Enemy>(8);
        }

        private int Cx(float x) => MathX.Clamp((int)((x - MinX) / CellSize), 0, Cols - 1);
        private int Cy(float y) => MathX.Clamp((int)((y - MinY) / CellSize), 0, Rows - 1);

        public void Rebuild(List<Enemy> enemies)
        {
            for (int i = 0; i < _cells.Length; i++) _cells[i].Clear();
            for (int i = 0; i < enemies.Count; i++)
            {
                Enemy e = enemies[i];
                if (!e.Alive) continue;
                int x0 = Cx(e.X - e.Radius), x1 = Cx(e.X + e.Radius);
                int y0 = Cy(e.Y - e.Radius), y1 = Cy(e.Y + e.Radius);
                for (int cy = y0; cy <= y1; cy++)
                    for (int cx = x0; cx <= x1; cx++)
                        _cells[cy * Cols + cx].Add(e);
            }
        }

        /// <summary>The enemies registered in the cell containing a point (may be empty).</summary>
        public List<Enemy> CellAt(float x, float y) => _cells[Cy(y) * Cols + Cx(x)];

        /// <summary>Appends each enemy whose cell range overlaps the circle exactly once (broad phase only).</summary>
        public void Query(float x, float y, float radius, List<Enemy> results, int stamp)
        {
            int x0 = Cx(x - radius), x1 = Cx(x + radius);
            int y0 = Cy(y - radius), y1 = Cy(y + radius);
            if (x0 == x1 && y0 == y1)
            {
                List<Enemy> single = _cells[y0 * Cols + x0];
                for (int i = 0; i < single.Count; i++) results.Add(single[i]);
                return;
            }
            _stamps.Clear();
            for (int cy = y0; cy <= y1; cy++)
            {
                for (int cx = x0; cx <= x1; cx++)
                {
                    List<Enemy> cell = _cells[cy * Cols + cx];
                    for (int i = 0; i < cell.Count; i++)
                    {
                        Enemy e = cell[i];
                        if (_stamps.ContainsKey(e.Id)) continue;
                        _stamps[e.Id] = stamp;
                        results.Add(e);
                    }
                }
            }
        }
    }
}
