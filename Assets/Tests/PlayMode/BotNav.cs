#if UNITY_EDITOR
using System.Collections.Generic;
using TFC.Game;
using UnityEngine;

namespace TFC.Tests.PlayMode
{
    /// <summary>
    /// Navigace bota po průchozích buňkách patra (BuiltFloor.Passable): A* s 8-okolím bez řezání rohů, cesta jako seznam
    /// středů buněk. Pohyb se posílá do ScriptedInput.Move; když bot 0,5 s stojí, cesta se přepočítá a bot se krátce
    /// vycentruje na buňku (případně zkusí náhodný směr).
    /// </summary>
    public sealed class BotNav
    {
        private static readonly Vector2Int[] Dirs =
        {
            new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1),
            new Vector2Int(1, 1), new Vector2Int(1, -1), new Vector2Int(-1, 1), new Vector2Int(-1, -1),
        };

        private const float WaypointTol = 0.28f;
        private const float StuckCheckSeconds = 0.5f;
        private const float StuckMinMove = 0.15f;
        private const float ReplanSeconds = 0.5f;
        /// <summary>Poloměr hráče (kolize 0,3) kvůli kontrole přímé čáry.</summary>
        private const float BodyRadius = 0.3f;

        private readonly ScriptedInput input;
        private readonly System.Random rng = new System.Random(4242);
        private List<Vector2> path;
        private int idx;
        private Vector2 pathTarget;
        private float sinceReplan;
        private Vector2 stuckPos;
        private float stuckT;
        private float jiggleT;
        private Vector2 jiggleDir;

        /// <summary>Kolikrát se cesta přepočítala (pro hlášení).</summary>
        public int Replans { get; private set; }
        /// <summary>Kolikrát bot uvízl (0,5 s bez pohybu), i když měl jít.</summary>
        public int StuckEvents { get; private set; }

        public BotNav(ScriptedInput input) { this.input = input; }

        public void Reset()
        {
            path = null; idx = 0; stuckT = 0; jiggleT = 0; sinceReplan = 0;
        }

        // ---------------- A* ----------------

        public static Vector2Int CellOf(Vector2 p) => new Vector2Int(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y));
        public static Vector2 Center(Vector2Int c) => new Vector2(c.x + 0.5f, c.y + 0.5f);

        /// <summary>Průchozí buňka nejblíž bodu (samotná buňka bodu, když je průchozí). Null, když žádná neexistuje.</summary>
        public static Vector2Int? NearestPassable(HashSet<Vector2Int> pass, Vector2 p)
        {
            var c = CellOf(p);
            if (pass.Contains(c)) return c;
            Vector2Int? best = null; float bestD = float.MaxValue;
            for (int r = 1; r <= 6 && best == null; r++)
                for (int dy = -r; dy <= r; dy++)
                    for (int dx = -r; dx <= r; dx++)
                    {
                        var n = new Vector2Int(c.x + dx, c.y + dy);
                        if (!pass.Contains(n)) continue;
                        float d = (Center(n) - p).sqrMagnitude;
                        if (d < bestD) { bestD = d; best = n; }
                    }
            if (best != null) return best;
            foreach (var n in pass)
            {
                float d = (Center(n) - p).sqrMagnitude;
                if (d < bestD) { bestD = d; best = n; }
            }
            return best;
        }

        private static float Heuristic(Vector2Int a, Vector2Int b)
        {
            int dx = Mathf.Abs(a.x - b.x), dy = Mathf.Abs(a.y - b.y);
            return (dx + dy) + (1.4142f - 2f) * Mathf.Min(dx, dy);
        }

        /// <summary>Nejkratší cesta ze středů buněk (8-okolí, diagonála jen když jsou obě sousední buňky volné). Null, když cíl není dosažitelný.</summary>
        public static List<Vector2> FindPath(HashSet<Vector2Int> pass, Vector2 from, Vector2 to)
        {
            var s = NearestPassable(pass, from);
            var g = NearestPassable(pass, to);
            if (s == null || g == null) return null;
            var start = s.Value; var goal = g.Value;
            var gScore = new Dictionary<Vector2Int, float> { [start] = 0 };
            var fScore = new Dictionary<Vector2Int, float> { [start] = Heuristic(start, goal) };
            var parent = new Dictionary<Vector2Int, Vector2Int>();
            var closed = new HashSet<Vector2Int>();
            var open = new List<Vector2Int> { start };
            bool found = false;
            while (open.Count > 0)
            {
                int bi = 0;
                for (int i = 1; i < open.Count; i++) if (fScore[open[i]] < fScore[open[bi]]) bi = i;
                var cur = open[bi];
                open[bi] = open[open.Count - 1]; open.RemoveAt(open.Count - 1);
                if (cur == goal) { found = true; break; }
                if (!closed.Add(cur)) continue;
                foreach (var d in Dirs)
                {
                    var n = cur + d;
                    if (!pass.Contains(n) || closed.Contains(n)) continue;
                    bool diag = d.x != 0 && d.y != 0;
                    if (diag && (!pass.Contains(new Vector2Int(cur.x + d.x, cur.y)) || !pass.Contains(new Vector2Int(cur.x, cur.y + d.y)))) continue;
                    float ng = gScore[cur] + (diag ? 1.4142f : 1f);
                    if (gScore.TryGetValue(n, out float old) && old <= ng) continue;
                    gScore[n] = ng;
                    fScore[n] = ng + Heuristic(n, goal);
                    parent[n] = cur;
                    open.Add(n);
                }
            }
            if (!found) return null;
            var cells = new List<Vector2Int> { goal };
            while (cells[cells.Count - 1] != start) cells.Add(parent[cells[cells.Count - 1]]);
            cells.Reverse();
            var res = new List<Vector2>(cells.Count);
            foreach (var c in cells) res.Add(Center(c));
            // poslední bod je přesný cíl, když leží v cílové buňce
            if (CellOf(to) == goal) res[res.Count - 1] = to;
            return res;
        }

        /// <summary>Vede přímá čára z a do b jen přes průchozí buňky (i s odstupem poloměru těla do stran)?</summary>
        public static bool ClearLine(HashSet<Vector2Int> pass, Vector2 a, Vector2 b)
        {
            var d = b - a;
            float len = d.magnitude;
            if (len < 1e-3f) return true;
            var dir = d / len;
            var perp = new Vector2(-dir.y, dir.x) * BodyRadius;
            int n = Mathf.CeilToInt(len / 0.2f);
            for (int i = 1; i <= n; i++)
            {
                var p = a + dir * Mathf.Min(len, i * 0.2f);
                if (!pass.Contains(CellOf(p)) || !pass.Contains(CellOf(p + perp)) || !pass.Contains(CellOf(p - perp))) return false;
            }
            return true;
        }

        // ---------------- pohyb ----------------

        /// <summary>
        /// Jeden snímek chůze k cíli. Nastaví input.Move. Vrací true, když bot dorazil (do tolerance <paramref name="tol"/>).
        /// </summary>
        public bool Step(HashSet<Vector2Int> pass, Vector2 pos, Vector2 target, float tol, float dt)
        {
            var d = target - pos;
            if (d.magnitude <= tol) { input.Move = Vector2.zero; stuckT = 0; return true; }

            // zaseknutí: 0,5 s skoro bez pohybu
            stuckT += dt;
            if (stuckT >= StuckCheckSeconds)
            {
                if ((pos - stuckPos).magnitude < StuckMinMove)
                {
                    StuckEvents++;
                    path = null;
                    jiggleT = 0.35f;
                    var cc = Center(CellOf(pos));
                    jiggleDir = (cc - pos).magnitude > 0.12f
                        ? (cc - pos).normalized
                        : Dirs[rng.Next(Dirs.Length)].x * Vector2.right + Dirs[rng.Next(Dirs.Length)].y * Vector2.up;
                    if (jiggleDir.sqrMagnitude < 0.01f) jiggleDir = Vector2.up;
                    jiggleDir.Normalize();
                }
                stuckPos = pos; stuckT = 0;
            }
            if (jiggleT > 0)
            {
                jiggleT -= dt;
                input.Move = jiggleDir;
                return false;
            }

            if (ClearLine(pass, pos, target))
            {
                path = null;
                input.Move = d.normalized;
                return false;
            }

            sinceReplan += dt;
            if (path == null || idx >= path.Count || sinceReplan >= ReplanSeconds || (target - pathTarget).magnitude > 1.2f)
            {
                path = FindPath(pass, pos, target);
                pathTarget = target; sinceReplan = 0; Replans++;
                idx = 0;
                // střed startovní buňky přeskočit, ať bot necouvá
                if (path != null && path.Count > 1 && CellOf(path[0]) == CellOf(pos)) idx = 1;
            }
            if (path == null) { input.Move = d.normalized; return false; } // nedosažitelné: aspoň přímo
            while (idx < path.Count - 1 && (path[idx] - pos).magnitude < WaypointTol) idx++;
            var wp = path[Mathf.Min(idx, path.Count - 1)];
            var to = wp - pos;
            input.Move = to.magnitude < 0.05f ? d.normalized : to.normalized;
            return false;
        }
    }
}
#endif
