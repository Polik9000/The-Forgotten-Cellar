using System.Collections.Generic;
using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>
    /// Podlaha trůnní síně, se kterou hýbe pán zla (Core BrokenGround). Kdo stojí na dlaždici, která se propadla, spadne: přijde o pár
    /// životů a prsten ho vrátí na nejbližší pevné místo. Úskokem se dá propast přeskočit.
    /// </summary>
    public class ArenaGround : MonoBehaviour
    {
        /// <summary>Řazení: nad podlahou arény (-100), pod vším ostatním.</summary>
        private const int Order = -96;

        /// <summary>Podlaha, která se právě hýbe (null = v téhle aréně stojí pevně).</summary>
        public static ArenaGround Current { get; private set; }

        private readonly BrokenGround ground = new BrokenGround();
        private readonly Dictionary<GridPos, SpriteRenderer> shown = new Dictionary<GridPos, SpriteRenderer>();
        private readonly List<GridPos> gone = new List<GridPos>();
        private GameConfig config;
        private PlayerController player;
        private Vector2 origin;
        private System.Func<Vector2, bool> standable;
        public System.Action<Vector2> OnFall { get; set; }

        /// <param name="origin">Levý dolní roh hrací plochy arény.</param>
        /// <param name="standable">Kde se dá stát, když podlaha drží (sloupy ne).</param>
        public static ArenaGround Create(GameConfig config, PlayerController player, Vector2 origin, System.Func<Vector2, bool> standable)
        {
            var g = new GameObject("ArenaGround").AddComponent<ArenaGround>();
            g.config = config; g.player = player; g.origin = origin; g.standable = standable;
            return Current = g;
        }

        private void OnDestroy() { if (Current == this) Current = null; }

        public GridPos CellAt(Vector2 p) => new GridPos(Mathf.FloorToInt(p.x - origin.x), Mathf.FloorToInt(p.y - origin.y));
        public Vector2 CenterOf(GridPos c) => origin + new Vector2(c.X + 0.5f, c.Y + 0.5f);
        public GroundCell At(Vector2 p) => ground.At(CellAt(p));
        /// <summary>Pevná zem, která se ani nechystá spadnout.</summary>
        public bool IsSafe(Vector2 p) => At(p) == GroundCell.Solid;
        private static bool Inside(GridPos c) => c.X >= 0 && c.Y >= 0 && c.X < ThroneIslands.Width && c.Y < ThroneIslands.Height;

        /// <summary>Kulatý kus podlahy popraská a na čas spadne.</summary>
        public void Collapse(Vector2 center, float radius, float warn, float open)
        {
            var c = CellAt(center);
            int r = Mathf.CeilToInt(radius);
            for (int y = -r; y <= r; y++) for (int x = -r; x <= r; x++)
                if (x * x + y * y <= radius * radius && Inside(new GridPos(c.X + x, c.Y + y))) ground.Break(new GridPos(c.X + x, c.Y + y), warn, open);
        }

        /// <summary>Rozlomí arénu na ostrůvky, nebo přesune mosty mezi nimi. Nové mosty se zvednou hned, staré nejdřív popraskají.</summary>
        public void Islands(System.Random rng, float warn)
        {
            var bridges = ThroneIslands.Bridges(rng);
            foreach (var c in ThroneIslands.Chasm())
                if (bridges.Contains(c)) ground.Mend(c); else ground.Break(c, warn, float.PositiveInfinity);
        }

        public void MendAll() => ground.MendAll();

        private void Update()
        {
            ground.Tick(Time.deltaTime);
            Draw();
            if (Time.deltaTime <= 0f || player == null || player.IsDead || player.IsDashing || At(player.transform.position) != GroundCell.Open) return;
            Vector2 safe = NearestSafe(player.transform.position);
            if (OnFall != null) OnFall(safe);
            else player.FallAndReturn(config.throne.fallDamage, safe, config.throne.fallDaze);
        }

        private Vector2 NearestSafe(Vector2 p)
        {
            Vector2 best = p; float dist = float.MaxValue;
            for (int y = 0; y < ThroneIslands.Height; y++) for (int x = 0; x < ThroneIslands.Width; x++)
            {
                var at = CenterOf(new GridPos(x, y));
                float d = (at - p).sqrMagnitude;
                if (d < dist && IsSafe(at) && standable(at) && !RisenRock.Covers(at)) { dist = d; best = at; }
            }
            return best;
        }

        private void Draw()
        {
            gone.Clear();
            foreach (var c in shown.Keys) if (ground.At(c) == GroundCell.Solid) gone.Add(c);
            foreach (var c in gone) { Destroy(shown[c].gameObject); shown.Remove(c); }
            foreach (var c in ground.Broken)
            {
                if (!shown.TryGetValue(c, out var sr))
                {
                    sr = World.MakeSprite("BrokenCell", config.art.crackedCell, CenterOf(c), Order, transform).GetComponent<SpriteRenderer>();
                    shown[c] = sr;
                }
                bool open = ground.At(c) == GroundCell.Open;
                // pod hranou pevné země je vidět zlom, dál už jen tma
                sr.sprite = !open ? config.art.crackedCell : ground.At(new GridPos(c.X, c.Y + 1)) == GroundCell.Open ? config.art.chasm : config.art.chasmEdge;
                sr.color = open ? Color.white : Color.Lerp(Color.white, new Color(1f, 0.45f, 0.35f), Mathf.PingPong(Time.time * 4f, 1f));
            }
        }
    }

    /// <summary>Kus skály, který pán zla vyzvedne ze země: chvíli stojí, zastaví střely a dá se za něj schovat.</summary>
    public class RisenRock : MonoBehaviour
    {
        public static readonly List<RisenRock> All = new List<RisenRock>();
        private const float Side = 0.9f;
        private float left;

        public static void Create(GameConfig config, Vector2 at, float seconds)
        {
            var go = World.MakeSprite("RisenRock", config.art.risenRock, at, 0);
            go.layer = LayerMask.NameToLayer("walls");
            go.AddComponent<YSort>();
            go.AddComponent<BoxCollider2D>().size = Vector2.one * (Side / go.transform.localScale.x);
            go.AddComponent<RisenRock>().left = seconds;
        }

        public static bool Covers(Vector2 p) => All.Exists(r => Mathf.Abs(r.transform.position.x - p.x) < 0.9f && Mathf.Abs(r.transform.position.y - p.y) < 0.9f);

        private void OnEnable() => All.Add(this);
        private void OnDisable() => All.Remove(this);
        private void Update() { if ((left -= Time.deltaTime) <= 0) Destroy(gameObject); }
    }
}
