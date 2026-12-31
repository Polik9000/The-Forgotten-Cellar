using System;
using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>
    /// Vajíčko Matky pavouků v aréně. Drží SpiderEgg z plánovače (čas tiká plánovač), hráč ho může rozbít útokem
    /// dřív, než se vylíhne. Posledních pár sekund má prasklý sprite. Po vylíhnutí vznikne malý pavouk.
    /// </summary>
    public class SpiderEggObject : MonoBehaviour, IHittable
    {
        private SpiderEgg egg;
        private EnemyDefinition boss;
        private DungeonBootstrap arena;
        private SpriteRenderer sr;
        private int floor, seed;
        private Action<EnemyController> onHatched;
        private bool cracking;

        public SpiderEgg Egg => egg;
        public Vector3 Position => transform.position;
        public bool CanBeHit => egg != null && egg.IsActive;
        public float ExtraReach => 0f;

        public static SpiderEggObject Create(DungeonBootstrap arena, EnemyDefinition boss, int floor, SpiderEgg egg, Vector2 pos, int seed, Action<EnemyController> onHatched)
        {
            var go = World.MakeSprite("SpiderEgg", boss.EggSprite, pos, 0);
            go.AddComponent<YSort>();
            var o = go.AddComponent<SpiderEggObject>();
            o.arena = arena; o.boss = boss; o.floor = floor; o.egg = egg; o.seed = seed; o.onHatched = onHatched;
            o.sr = go.GetComponent<SpriteRenderer>();
            return o;
        }

        private void OnEnable() { Hittables.Register(this); }
        private void OnDisable() { Hittables.Unregister(this); }

        private void Update()
        {
            if (egg == null) return;
            if (egg.Hatched) { Hatch(); return; }
            if (egg.Broken) { Destroy(gameObject); return; }
            if (!cracking && boss.EggCrackingSprite != null && egg.Remaining <= boss.EggCrackTime)
            {
                cracking = true;
                sr.sprite = boss.EggCrackingSprite;
            }
        }

        public bool TakeDamage(float dmg, Vector2 from, SkillId by = SkillId.Melee, RuneEffects runes = default)
        {
            if (egg == null || !egg.Break()) return false;
            var fx = World.MakeSprite("EggBurst", sr.sprite, transform.position, 1500);
            fx.transform.localScale *= 1.5f;
            fx.GetComponent<SpriteRenderer>().color = new Color(1f, 0.95f, 0.6f);
            fx.AddComponent<TimedVisual>().life = 0.25f;
            Destroy(gameObject);
            return true;
        }

        /// <summary>Boss padl: vajíčko zmizí a nic se z něj nevylíhne, ani kdyby mělo právě v tomhle snímku.</summary>
        public void Discard()
        {
            egg = null;
            Destroy(gameObject);
        }

        private void Hatch()
        {
            var def = boss.Spiderling;
            if (def != null && arena != null && arena.Player != null)
            {
                var room = arena.Floor.Rooms[0].Area;
                var at = EnemyController.FreeSpawnNear(room, transform.position, def.BodyRadius);
                if (!at.HasValue) return;
                var e = EnemyController.Create(arena.Config, def, floor, 0, room, at.Value, arena.Player, seed);
                e.Active = true;
                arena.Enemies.Add(e);
                onHatched?.Invoke(e);
            }
            else Debug.LogWarning("[SpiderEggObject] Boss nemá Spiderling, vajíčko se vylíhlo naprázdno.");
            egg = null;
            Destroy(gameObject);
        }
    }
}
