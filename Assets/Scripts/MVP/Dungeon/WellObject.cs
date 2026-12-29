using UnityEngine;

namespace TFC.Game
{
    /// <summary>
    /// Studna v kobce. Kamenný spodek je pevný, stříška nad ním ne: kdo je za ní, na toho je skrz ni vidět.
    /// Překáží jen chůzi (vrstva Default), střely a výhled ne.
    /// </summary>
    public class WellObject : MonoBehaviour
    {
        /// <summary>Kámen na zemi vůči středu obrázku (dlaždice), podle řádků 13–28 z 30 v obrázku. Po stranách a vzadu
        /// o kousek širší, aby hráč nemohl stát na políčku, kam za ním nepřátelé nesmějí (3 políčka kolem středu).</summary>
        private static readonly Rect Base = new Rect(-1.21f, -0.87f, 2.42f, 1.08f);
        /// <summary>Kde se dá za stříšku schovat (dlaždice kolem středu) a jak moc zprůhlední.</summary>
        private static readonly Rect Behind = new Rect(-1.1f, 0f, 2.2f, 1.3f);
        private const float SeeThrough = 0.4f, FadeSpeed = 6f, BodyRadius = 0.32f;

        private DungeonBootstrap dungeon;
        private SpriteRenderer sr;

        public float Alpha => sr.color.a;

        public static WellObject Create(GameConfig config, Vector2 at, DungeonBootstrap dungeon)
        {
            var go = World.MakeSprite("DungeonWell", config.art.dungeonWell, at, -30);
            go.AddComponent<YSort>();
            var box = go.AddComponent<BoxCollider2D>();
            float scale = go.transform.localScale.x;
            box.size = Base.size / scale;
            box.offset = Base.center / scale;
            var w = go.AddComponent<WellObject>();
            w.dungeon = dungeon;
            w.sr = go.GetComponent<SpriteRenderer>();
            return w;
        }

        /// <summary>Kdo by stál v kameni (hra uložená, když ještě pevný nebyl), toho posune před studnu.</summary>
        public Vector2 PushOut(Vector2 p)
        {
            Vector2 local = p - (Vector2)transform.position;
            var body = new Rect(Base.xMin - BodyRadius, Base.yMin - BodyRadius, Base.width + 2 * BodyRadius, Base.height + 2 * BodyRadius);
            return body.Contains(local) ? (Vector2)transform.position + new Vector2(local.x, body.yMin - 0.05f) : p;
        }

        private bool Hides(Vector2 p) => Behind.Contains(p - (Vector2)transform.position);

        private void Update()
        {
            bool someone = dungeon.Player != null && Hides(dungeon.Player.transform.position);
            foreach (var e in dungeon.Enemies) if (!someone && e != null) someone = Hides(e.transform.position);
            var c = sr.color;
            c.a = Mathf.MoveTowards(c.a, someone ? SeeThrough : 1f, Time.deltaTime * FadeSpeed);
            sr.color = c;
        }
    }
}
