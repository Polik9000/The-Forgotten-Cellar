using UnityEngine;

namespace TFC.Game
{
    /// <summary>
    /// Studna v kobce. Kamenný spodek je pevný, stříška nad ním ne: kdo je za ní, na toho je skrz ni vidět.
    /// Překáží jen chůzi (vrstva Default), střely a výhled ne.
    /// </summary>
    public class WellObject : MonoBehaviour
    {
        /// <summary>Zaoblený kamenný spodek v jednotkách světa vůči středu obrázku.</summary>
        private static readonly Rect Base = new Rect(-0.95f, -0.87f, 1.9f, 1.08f);
        /// <summary>Kde se dá za stříšku schovat (dlaždice kolem středu) a jak moc zprůhlední.</summary>
        private static readonly Rect Behind = new Rect(-1.1f, 0f, 2.2f, 1.3f);
        private const float SeeThrough = 0.4f, FadeSpeed = 6f, BodyRadius = 0.32f;

        private DungeonBootstrap dungeon;
        private SpriteRenderer stone, roof;
        private Sprite baseSprite, roofSprite;

        public float Alpha => roof.color.a;
        public static Rect Footprint(Vector2 at) => new Rect(at + Base.position, Base.size);

        public static WellObject Create(GameConfig config, Vector2 at, DungeonBootstrap dungeon)
        {
            var go = World.MakeSprite("DungeonWell", config.art.dungeonWell, at, -30);
            go.AddComponent<YSort>();
            var box = go.AddComponent<CapsuleCollider2D>();
            box.direction = CapsuleDirection2D.Horizontal;
            float scale = go.transform.localScale.x;
            box.size = Base.size / scale;
            box.offset = Base.center / scale;
            var w = go.AddComponent<WellObject>();
            w.dungeon = dungeon;
            var sr = go.GetComponent<SpriteRenderer>();
            var sprite = sr.sprite;
            sr.enabled = false;
            var rect = sprite.rect;
            float split = Mathf.Round(rect.height * 0.55f);
            var pivot = new Vector2(0.5f, 0.5f);
            w.baseSprite = Sprite.Create(sprite.texture, new Rect(rect.x, rect.y, rect.width, split), pivot, sprite.pixelsPerUnit);
            w.roofSprite = Sprite.Create(sprite.texture, new Rect(rect.x, rect.y + split, rect.width, rect.height - split), pivot, sprite.pixelsPerUnit);
            float perPixel = scale / sprite.pixelsPerUnit;
            Vector2 bottomAt = at + (new Vector2(rect.width * 0.5f, split * 0.5f) - sprite.pivot) * perPixel;
            Vector2 roofAt = at + (new Vector2(rect.width * 0.5f, (rect.height + split) * 0.5f) - sprite.pivot) * perPixel;
            w.stone = World.MakeSprite("WellStone", w.baseSprite, bottomAt, sr.sortingOrder, go.transform, false).GetComponent<SpriteRenderer>();
            w.roof = World.MakeSprite("WellRoof", w.roofSprite, roofAt, sr.sortingOrder + 1, go.transform, false).GetComponent<SpriteRenderer>();
            go.GetComponent<YSort>().SortBy(w.stone);
            return w;
        }

        private void OnDestroy()
        {
            if (baseSprite != null) Destroy(baseSprite);
            if (roofSprite != null) Destroy(roofSprite);
        }

        /// <summary>Kdo by stál v kameni (hra uložená, když ještě pevný nebyl), toho posune před studnu.</summary>
        public Vector2 PushOut(Vector2 p)
        {
            Vector2 local = p - (Vector2)transform.position;
            float halfLine = (Base.width - Base.height) * 0.5f;
            float closestX = Mathf.Clamp(local.x, -halfLine, halfLine);
            var offset = local - new Vector2(closestX, Base.center.y);
            if (offset.magnitude >= Base.height * 0.5f + BodyRadius) return p;
            return (Vector2)transform.position + new Vector2(local.x, Base.yMin - BodyRadius - 0.05f);
        }

        private bool Hides(Vector2 p) => Behind.Contains(p - (Vector2)transform.position);

        private void Update()
        {
            bool someone = dungeon.Player != null && Hides(dungeon.Player.transform.position);
            foreach (var e in dungeon.Enemies) if (!someone && e != null) someone = Hides(e.transform.position);
            var c = roof.color;
            c.a = Mathf.MoveTowards(c.a, someone ? SeeThrough : 1f, Time.deltaTime * FadeSpeed);
            roof.color = c;
        }

        private void LateUpdate() => roof.sortingOrder = stone.sortingOrder + 1;
    }
}
