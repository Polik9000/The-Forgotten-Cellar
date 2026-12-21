using System.Collections.Generic;
using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>
    /// Nepřítel v kobce: HP, poškození, smrt (XP, drop masa), pohyb s ohledem na zdi, kontaktní útok a záblesk.
    /// Samotné chování řeší komponenta <see cref="EnemyBrain"/> (RatAI, BatAI, …) nad Core stavovými automaty.
    /// Čísla (HP, poškození, rychlosti, časy) jsou v EnemyDefinition assetu.
    /// Nepřítel je aktivní jen ve své místnosti a nevyjde z jejího vnitřku.
    /// </summary>
    public class EnemyController : MonoBehaviour, IHittable
    {
        public static readonly List<EnemyController> All = new List<EnemyController>();
        public static List<EnemyController> AllCopy() => new List<EnemyController>(All);

        /// <summary>Poloměr kruhu, kterým se při pohybu testuje kolize se zdí.</summary>
        private const float WallProbeRadius = 0.3f;

        public EnemyDefinition Definition { get; private set; }
        /// <summary>Poloměr těla pro kontaktní zásah (jednotky = dlaždice), z assetu.</summary>
        public float Radius => Definition.BodyRadius;
        public int Floor { get; private set; }
        public int RoomId { get; private set; }
        public float Hp { get; private set; }
        public bool Active { get; set; }
        public bool CanBeHit => Definition != null && (brain == null || brain.CanBeHit);
        /// <summary>Volá se v Die() před zničením objektu (boss tím uklízí arénu).</summary>
        public event System.Action<EnemyController> Died;

        public PlayerController Player => player;
        public GameConfig Config => config;
        public Rect Bounds => bounds;
        public SpriteRenderer Renderer => sr;
        public System.Random Rng => rng;
        public EnemyBrain Brain => brain;
        public Vector3 Position => transform.position;

        private PlayerController player;
        private GameConfig config;
        private Rect bounds;
        private SpriteRenderer sr;
        private EnemyBrain brain;
        private float atkCd, flash;
        private System.Random rng;

        public static EnemyController Create(GameConfig config, EnemyDefinition def, int floor, int roomId, Rect interior, Vector2 pos, PlayerController player, int seed)
        {
            GameObject go;
            if (def.Prefab != null)
            {
                // Prefab (Tobias ho může upravit); chybějící komponenty se doplní, ať instance funguje vždy.
                go = Instantiate(def.Prefab, pos, Quaternion.identity);
                go.name = def.DisplayName;
                if (go.GetComponent<SpriteRenderer>() == null)
                {
                    var psr = go.AddComponent<SpriteRenderer>();
                    psr.sprite = def.Sprite;
                    go.transform.localScale = Vector3.one * World.SpriteScale;
                }
                if (go.GetComponent<YSort>() == null) go.AddComponent<YSort>();
            }
            else
            {
                go = World.MakeSprite(def.DisplayName, def.Sprite, pos, 0);
                go.AddComponent<YSort>();
            }
            var e = go.GetComponent<EnemyController>();
            if (e == null) e = go.AddComponent<EnemyController>();
            e.config = config; e.Definition = def; e.Floor = floor; e.RoomId = roomId; e.bounds = interior; e.player = player;
            e.sr = go.GetComponent<SpriteRenderer>();
            e.Hp = def.MaxHpOnFloor(floor);
            e.rng = new System.Random(seed);
            e.atkCd = 0.6f;
            e.brain = go.GetComponent<EnemyBrain>();
            if (e.brain == null) e.brain = EnemyBrain.AddFor(go, def.Behavior);
            // Init až teď: mozek potřebuje definici, hráče, hranice a rng
            if (e.brain != null) e.brain.Init(e);
            return e;
        }

        private void OnEnable() { All.Add(this); Hittables.Register(this); }
        private void OnDisable() { All.Remove(this); Hittables.Unregister(this); }

        public void TakeDamage(float dmg, Vector2 from)
        {
            if (!CanBeHit) return;
            Hp -= dmg;
            flash = 0.12f;
            GameEvents.RaiseEnemyHit(Definition.Id);
            var away = ((Vector2)transform.position - from).normalized;
            Move(away * 0.5f);
            if (Hp <= 0) Die();
        }

        private void Die()
        {
            GameEvents.RaiseEnemyKilled(Definition.Id, Floor);
            GameSession.AwardKill(Definition.Xp, Definition.KillXpFloor(Floor));
            // syrové maso (TODO 8): šance je v assetu nepřítele, hod stejnou funkcí jako otrava (FoodRules.Roll)
            if (Definition.MeatDropChance > 0 && config.rawMeat != null && FoodRules.Roll(Definition.MeatDropChance, rng))
            {
                var g = World.MakeSprite("RawMeat", config.rawMeat.Icon, transform.position, 5);
                var p = g.AddComponent<Pickup>(); p.item = config.rawMeat; p.player = player.transform;
            }
            Died?.Invoke(this);
            Destroy(gameObject);
        }

        public float Dist => Vector2.Distance(transform.position, player.transform.position);
        public Vector2 DirToPlayer => ((Vector2)(player.transform.position - transform.position)).normalized;

        private Vector2 ClampToRoom(Vector2 p)
        {
            const float margin = 0.5f;
            return new Vector2(Mathf.Clamp(p.x, bounds.xMin + margin, bounds.xMax - margin), Mathf.Clamp(p.y, bounds.yMin + margin, bounds.yMax - margin));
        }

        private static bool WallAt(Vector2 p) => Physics2D.OverlapCircle(p, WallProbeRadius, LineOfSight.WallsMask) != null;

        /// <summary>
        /// Posun s omezením na vnitřek místnosti a na zdi. Když by cíl kolidoval se zdí, zkusí se posun jen v ose X, pak jen v Y.
        /// Vrací true, když se narazilo (na okraj místnosti nebo zeď).
        /// </summary>
        public bool Move(Vector2 delta)
        {
            Vector2 from = transform.position;
            Vector2 wanted = from + delta;
            Vector2 target = ClampToRoom(wanted);
            bool hit = (target - wanted).sqrMagnitude > 1e-6f;
            if (WallAt(target))
            {
                hit = true;
                var tx = ClampToRoom(from + new Vector2(delta.x, 0));
                var ty = ClampToRoom(from + new Vector2(0, delta.y));
                if (Mathf.Abs(delta.x) > 1e-5f && !WallAt(tx)) target = tx;
                else if (Mathf.Abs(delta.y) > 1e-5f && !WallAt(ty)) target = ty;
                else target = from;
            }
            transform.position = target;
            return hit;
        }

        private void Update()
        {
            if (Definition == null || !Active || player == null || player.IsDead) return;
            float dt = Time.deltaTime;
            atkCd -= dt;
            flash -= dt;
            if (brain == null) return;
            if (!brain.OwnsColor)
                sr.color = flash > 0 ? new Color(1f, 0.6f, 0.6f) : Color.white;
            if (DirToPlayer.x != 0) sr.flipX = DirToPlayer.x > 0; // sprity hledí doleva
            brain.Tick(dt);
        }

        /// <summary>Honí hráče v dosahu a při kontaktu zaútočí.</summary>
        public void Chase(float dt, float speed)
        {
            if (Dist > Definition.ChaseRange) return;
            if (Dist > Radius * 1.1f) Move(DirToPlayer * speed * dt);
            ContactAttack();
        }

        /// <summary>Kontaktní útok, když je hráč na dosah a útok je nabitý. Vrací true, když hráč utržil zásah.</summary>
        public bool ContactAttack()
        {
            if (atkCd > 0) return false;
            if (Dist <= Radius + Definition.AttackRange + 0.35f)
            {
                atkCd = Definition.AttackSpeed;
                return player.Hurt(Definition.DmgOnFloor(Floor), Definition.Id);
            }
            return false;
        }
    }
}
