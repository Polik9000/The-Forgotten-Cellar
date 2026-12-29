using System;
using System.Collections.Generic;

namespace TFC.Core
{
    /// <summary>
    /// Mřížka jedné místnosti pro pohyb nepřátel: posun kruhu, který po překážkách klouže, a nejkratší cesta kolem nich.
    /// Souřadnice jsou v dlaždicích od levého dolního rohu místnosti, buňka (x, y) je čtverec x..x+1 krát y..y+1.
    /// Volné jsou i okrajové dlaždice, protože hráč na ně může taky. Čistá logika bez Unity.
    /// Cesta počítá s nepřáteli velkými jednu dlaždici: větší by se mohl zaseknout v jednodlaždicové uličce u zdi.
    /// Bossovi to nevadí, protože jeho aréna takové uličky nemá; velký nepřítel do běžných místností by potřeboval úpravu.
    /// </summary>
    public class RoomGrid
    {
        /// <summary>Delší posun se dělí na kroky, aby kruh překážku nepřeskočil.</summary>
        private const float MaxStep = 0.1f;
        /// <summary>Menší oprava polohy než tohle není náraz, jen zaokrouhlení (pes běžící podél zdi by se jinak hned omráčil).</summary>
        private const float HitTolerance = 1e-3f;
        /// <summary>O kolik širší místo potřebuje cesta než samotné tělo, aby se o roh neotíralo.</summary>
        private const float PathMargin = 0.05f;

        public int Width { get; }
        public int Height { get; }

        private readonly bool[] blocked;
        /// <summary>Počet kroků od cílové buňky (−1 = nedosažitelné). Společné pro všechny nepřátele, kteří jdou za stejným cílem.</summary>
        private readonly int[] steps;
        private readonly Queue<int> queue = new Queue<int>();
        private int stepsGoal = -1;

        public RoomGrid(int width, int height, Func<int, int, bool> isObstacle = null)
        {
            if (width < 1 || height < 1) throw new ArgumentOutOfRangeException(nameof(width), "Místnost musí mít aspoň jednu dlaždici.");
            Width = width; Height = height;
            blocked = new bool[width * height];
            steps = new int[width * height];
            if (isObstacle == null) return;
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    blocked[y * width + x] = isObstacle(x, y);
        }

        /// <summary>Něco tu stojí (studna): od teď se to obchází.</summary>
        public void Block(int x, int y)
        {
            if (!Inside(x, y)) return;
            blocked[y * Width + x] = true;
            stepsGoal = -1;
        }

        private bool Inside(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;
        private bool IsObstacle(int x, int y) => Inside(x, y) && blocked[y * Width + x];
        public bool IsFree(int x, int y) => Inside(x, y) && !blocked[y * Width + x];

        // ---------------- posun ----------------

        /// <summary>
        /// Posune kruh o (dx, dy). Překážka ani okraj ho nepustí, podél nich ale klouže; kdo v překážce už vězí, toho vytlačí ven.
        /// <paramref name="edge"/> je nejmenší vzdálenost středu od okraje místnosti. Vrací true, když do něčeho narazil.
        /// </summary>
        public bool Move(ref float x, ref float y, float dx, float dy, float radius, float edge)
        {
            float length = Length(dx, dy), limit = Width + Height;
            if (length > limit) { dx *= limit / length; dy *= limit / length; length = limit; }
            int n = Math.Max(1, (int)Math.Ceiling(length / MaxStep));
            bool hit = false;
            for (int i = 0; i < n; i++)
            {
                x += dx / n;
                y += dy / n;
                hit |= PushOut(ref x, ref y, radius);
                hit |= Clamp(ref x, edge, Width - edge);
                hit |= Clamp(ref y, edge, Height - edge);
            }
            return hit;
        }

        private static bool Clamp(ref float v, float min, float max)
        {
            float to = min > max ? (min + max) / 2f : v < min ? min : v > max ? max : v;
            bool hit = Math.Abs(to - v) > HitTolerance;
            v = to;
            return hit;
        }

        private bool PushOut(ref float x, ref float y, float radius)
        {
            int cx = Floor(x), cy = Floor(y);
            if (IsObstacle(cx, cy)) LeaveObstacle(ref x, ref y, cx, cy, radius);
            bool pushed = false;
            // nejdřív stěny přímo vedle, pak rohy: jinak by spára mezi dvěma bloky odstrkovala šikmo
            for (int pass = 0; pass < 2; pass++)
                for (int gy = cy - 1; gy <= cy + 1; gy++)
                    for (int gx = cx - 1; gx <= cx + 1; gx++)
                    {
                        if (!IsObstacle(gx, gy) || (gx != cx && gy != cy) != (pass == 1)) continue;
                        float ex = x - Math.Max(gx, Math.Min(gx + 1, x)), ey = y - Math.Max(gy, Math.Min(gy + 1, y));
                        float d = Length(ex, ey);
                        if (d >= radius || d < 1e-6f) continue;
                        x += ex / d * (radius - d);
                        y += ey / d * (radius - d);
                        pushed |= radius - d > HitTolerance;
                    }
            return pushed;
        }

        /// <summary>Střed vězí v překážce (třeba po odhození): nejkratší cestou ven na volnou stranu.</summary>
        private void LeaveObstacle(ref float x, ref float y, int cx, int cy, float radius)
        {
            float best = float.MaxValue, bx = x, by = y;
            void Side(int gx, int gy, float distance, float tx, float ty)
            {
                if (!IsFree(gx, gy) || distance >= best) return;
                best = distance; bx = tx; by = ty;
            }
            Side(cx - 1, cy, x - cx, cx - radius, y);
            Side(cx + 1, cy, cx + 1 - x, cx + 1 + radius, y);
            Side(cx, cy - 1, y - cy, x, cy - radius);
            Side(cx, cy + 1, cy + 1 - y, x, cy + 1 + radius);
            x = bx; y = by;
        }

        // ---------------- cesta ----------------

        /// <summary>
        /// Jednotkový směr z bodu k cíli: rovně, když tělo projde bez dotyku, jinak na nejvzdálenější bod nejkratší cesty,
        /// na který rovně projde. Nula, když je cíl tady nebo k němu cesta nevede.
        /// </summary>
        public void Steer(float x, float y, float goalX, float goalY, float radius, out float dx, out float dy)
        {
            float clear = radius + PathMargin;
            if (!ClearLine(x, y, goalX, goalY, clear))
            {
                int cell = CellAt(x, y), goal = CellAt(goalX, goalY);
                Flood(goal);
                // když není vidět ani na sousední buňku, nejdřív na střed té vlastní
                goalX = cell % Width + 0.5f; goalY = cell / Width + 0.5f;
                for (int c = NextOnPath(cell); c >= 0; c = NextOnPath(c))
                {
                    float px = c % Width + 0.5f, py = c / Width + 0.5f;
                    if (!ClearLine(x, y, px, py, clear)) break;
                    goalX = px; goalY = py;
                }
            }
            dx = goalX - x; dy = goalY - y;
            float length = Length(dx, dy);
            if (length < 1e-4f) { dx = dy = 0; return; }
            dx /= length; dy /= length;
        }

        /// <summary>Projde kruh rovně z bodu do bodu, aniž by se dotkl překážky?</summary>
        public bool ClearLine(float ax, float ay, float bx, float by, float radius)
        {
            int x0 = Floor(Math.Min(ax, bx) - radius), x1 = Floor(Math.Max(ax, bx) + radius);
            int y0 = Floor(Math.Min(ay, by) - radius), y1 = Floor(Math.Max(ay, by) + radius);
            for (int gy = y0; gy <= y1; gy++)
                for (int gx = x0; gx <= x1; gx++)
                {
                    if (!IsObstacle(gx, gy)) continue;
                    // překážka zvětšená o poloměr těla = dva obdélníky a čtyři zaoblené rohy
                    if (CrossesBox(ax, ay, bx, by, gx - radius, gy, gx + 1 + radius, gy + 1)) return false;
                    if (CrossesBox(ax, ay, bx, by, gx, gy - radius, gx + 1, gy + 1 + radius)) return false;
                    for (int i = 0; i < 4; i++)
                        if (DistanceToSegment(gx + (i & 1), gy + (i >> 1), ax, ay, bx, by) < radius) return false;
                }
            return true;
        }

        private static bool CrossesBox(float ax, float ay, float bx, float by, float minX, float minY, float maxX, float maxY)
        {
            float from = 0f, to = 1f;
            return Cut(ax, bx - ax, minX, maxX, ref from, ref to) && Cut(ay, by - ay, minY, maxY, ref from, ref to);
        }

        /// <summary>Zúží úsek přímky (0–1) na část mezi dvěma hranami. False = nic nezbylo.</summary>
        private static bool Cut(float start, float delta, float min, float max, ref float from, ref float to)
        {
            if (Math.Abs(delta) < 1e-9f) return start > min && start < max;
            float a = (min - start) / delta, b = (max - start) / delta;
            from = Math.Max(from, Math.Min(a, b));
            to = Math.Min(to, Math.Max(a, b));
            return from < to;
        }

        private static float DistanceToSegment(float px, float py, float ax, float ay, float bx, float by)
        {
            float dx = bx - ax, dy = by - ay, len2 = dx * dx + dy * dy;
            float t = len2 < 1e-12f ? 0f : Math.Max(0f, Math.Min(1f, ((px - ax) * dx + (py - ay) * dy) / len2));
            return Length(px - ax - t * dx, py - ay - t * dy);
        }

        /// <summary>Kolik kroků je ze všech buněk k cíli (do šířky po čtyřech směrech). Počítá se znovu, jen když se cíl změní.</summary>
        private void Flood(int goal)
        {
            if (goal == stepsGoal) return;
            stepsGoal = goal;
            for (int i = 0; i < steps.Length; i++) steps[i] = -1;
            steps[goal] = 0;
            queue.Clear();
            queue.Enqueue(goal);
            while (queue.Count > 0)
            {
                int c = queue.Dequeue(), x = c % Width, y = c / Width;
                Visit(x + 1, y, steps[c] + 1); Visit(x - 1, y, steps[c] + 1);
                Visit(x, y + 1, steps[c] + 1); Visit(x, y - 1, steps[c] + 1);
            }
        }

        private void Visit(int x, int y, int distance)
        {
            if (!IsFree(x, y) || steps[y * Width + x] >= 0) return;
            steps[y * Width + x] = distance;
            queue.Enqueue(y * Width + x);
        }

        /// <summary>Další buňka na cestě k cíli, šikmo jen když jsou volné obě strany. −1 = cíl, nebo cesta nevede.</summary>
        private int NextOnPath(int cell)
        {
            int best = -1, bestSteps = steps[cell], x = cell % Width, y = cell / Width;
            if (bestSteps <= 0) return -1;
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (!IsFree(x + dx, y + dy) || !IsFree(x + dx, y) || !IsFree(x, y + dy)) continue;
                    int s = steps[(y + dy) * Width + x + dx];
                    if (s < 0 || s >= bestSteps) continue;
                    bestSteps = s; best = (y + dy) * Width + x + dx;
                }
            return best;
        }

        /// <summary>Buňka pod bodem; bod mimo místnost (hráč v chodbě) patří k nejbližší okrajové.</summary>
        private int CellAt(float x, float y) =>
            Math.Max(0, Math.Min(Height - 1, Floor(y))) * Width + Math.Max(0, Math.Min(Width - 1, Floor(x)));

        private static int Floor(float v) => (int)Math.Floor(v);
        private static float Length(float x, float y) => (float)Math.Sqrt(x * x + y * y);
    }
}
