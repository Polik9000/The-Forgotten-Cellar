using System.Collections.Generic;

namespace TFC.Core
{
    public enum GroundCell { Solid, Cracking, Open }

    /// <summary>Podlaha trůnní síně: dlaždice nejdřív popraská, pak se propadne a po čase se zase zvedne (nebo zůstane pryč).</summary>
    public sealed class BrokenGround
    {
        private sealed class Cell { public float Warn, Open; }
        private readonly Dictionary<GridPos, Cell> cells = new Dictionary<GridPos, Cell>();
        private readonly List<GridPos> done = new List<GridPos>();

        public IEnumerable<GridPos> Broken => cells.Keys;

        /// <param name="open">Jak dlouho zůstane propadlá (s), PositiveInfinity = napořád.</param>
        public void Break(GridPos at, float warn, float open)
        {
            if (!cells.TryGetValue(at, out var c)) { cells[at] = new Cell { Warn = warn, Open = open }; return; }
            if (open > c.Open) c.Open = open; // už se propadá: jen zůstane pryč déle
        }

        /// <summary>Dlaždice se vrátí na místo.</summary>
        public void Mend(GridPos at) => cells.Remove(at);
        public void MendAll() => cells.Clear();

        public GroundCell At(GridPos at) => !cells.TryGetValue(at, out var c) ? GroundCell.Solid : c.Warn > 0 ? GroundCell.Cracking : GroundCell.Open;

        public void Tick(float dt)
        {
            done.Clear();
            foreach (var p in cells)
            {
                if (p.Value.Warn > 0) { p.Value.Warn -= dt; continue; }
                p.Value.Open -= dt;
                if (p.Value.Open <= 0) done.Add(p.Key);
            }
            foreach (var p in done) cells.Remove(p);
        }
    }

    /// <summary>
    /// Poslední fáze v trůnní síni: šest ostrůvků (3 × 2), propast mezi nimi a mosty, které se přesouvají. Mostů je vždycky tolik,
    /// aby se dalo dojít na každý ostrůvek.
    /// </summary>
    public static class ThroneIslands
    {
        public const int Width = 17, Height = 11, Columns = 3, Rows = 2;
        private static bool GapX(int x) => x == 4 || x == 5 || x == 11 || x == 12;
        private static bool GapY(int y) => y >= 4 && y <= 6;
        private static readonly int[] CenterX = { 2, 8, 14 }, CenterY = { 2, 8 };

        public static GridPos Center(int island) => new GridPos(CenterX[island % Columns], CenterY[island / Columns]);

        public static int Nearest(float x, float y)
        {
            int best = 0; float dist = float.MaxValue;
            for (int i = 0; i < Columns * Rows; i++)
            {
                var c = Center(i);
                float d = (c.X - x) * (c.X - x) + (c.Y - y) * (c.Y - y);
                if (d < dist) { dist = d; best = i; }
            }
            return best;
        }

        public static List<GridPos> Chasm()
        {
            var res = new List<GridPos>();
            for (int y = 0; y < Height; y++) for (int x = 0; x < Width; x++) if (GapX(x) || GapY(y)) res.Add(new GridPos(x, y));
            return res;
        }

        /// <summary>Dlaždice mostů: náhodná kostra, která spojí všech šest ostrůvků.</summary>
        public static HashSet<GridPos> Bridges(System.Random rng)
        {
            var links = new List<(int a, int b)>();
            for (int i = 0; i < Columns * Rows; i++)
            {
                if (i % Columns < Columns - 1) links.Insert(rng.Next(links.Count + 1), (i, i + 1));
                if (i + Columns < Columns * Rows) links.Insert(rng.Next(links.Count + 1), (i, i + Columns));
            }
            var group = new int[Columns * Rows];
            for (int i = 0; i < group.Length; i++) group[i] = i;
            var cells = new HashSet<GridPos>();
            foreach (var (a, b) in links)
            {
                int from = group[b], to = group[a];
                if (from == to) continue;
                for (int i = 0; i < group.Length; i++) if (group[i] == from) group[i] = to;
                AddBridge(cells, a, b);
            }
            return cells;
        }

        private static void AddBridge(HashSet<GridPos> cells, int a, int b)
        {
            GridPos p = Center(a), q = Center(b);
            // most je dva pole široký
            for (int x = p.X; x <= q.X; x++) for (int y = p.Y; y <= q.Y; y++)
            {
                if (!GapX(x) && !GapY(y)) continue;
                cells.Add(new GridPos(x, y));
                cells.Add(p.Y == q.Y ? new GridPos(x, y - 1) : new GridPos(x - 1, y));
            }
        }
    }
}
