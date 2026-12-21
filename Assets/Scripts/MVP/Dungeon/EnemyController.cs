using System;
using System.Collections.Generic;
using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>
    /// Nepřítel v kobce. Tenká vrstva nad Core stavovými automaty (BatFlight, ChargerStateMachine, AmbushState,
    /// KiteBehavior, TongueAttack). Čísla (HP, poškození, rychlosti, časy) jsou v EnemyDefinition assetu.
    /// Nepřítel je aktivní jen ve své místnosti a nevyjde z jejího vnitřku.
    /// </summary>
    public class EnemyController : MonoBehaviour
    {
        public static readonly List<EnemyController> All = new List<EnemyController>();
        public static List<EnemyController> AllCopy() => new List<EnemyController>(All);

        /// <summary>Poloměr těla pro kontaktní zásah (jednotky = dlaždice).</summary>
        private const float BodyRadius = 0.55f;
        /// <summary>Rychlost střely pavouka (není v B3, placeholder).</summary>
        private const float WebSpeed = 6f;

        public EnemyDefinition Definition { get; private set; }
        public int Floor { get; private set; }
        public int RoomId { get; private set; }
        public float Hp { get; private set; }
        public bool Active { get; set; }
        public bool CanBeHit => ambush == null || ambush.CanBeHit;

        private PlayerController player;
        private GameConfig config;
        private Rect bounds;
        private SpriteRenderer sr;
        private float atkCd, flash, bob;
        private Vector2 dirLock;

        private BatFlight bat;
        private ChargerStateMachine charger;
        private AmbushState ambush;
        private KiteBehavior kite;
        private TongueAttack tongue;
        private GameObject mark;
        private float lungeTimer;
        private System.Random rng;

        public static EnemyController Create(GameConfig config, EnemyDefinition def, int floor, int roomId, Rect interior, Vector2 pos, PlayerController player, int seed)
        {
            var go = World.MakeSprite(def.DisplayName, def.Sprite, pos, 0);
            go.AddComponent<YSort>();
            var e = go.AddComponent<EnemyController>();
            e.config = config; e.Definition = def; e.Floor = floor; e.RoomId = roomId; e.bounds = interior; e.player = player;
            e.sr = go.GetComponent<SpriteRenderer>();
            e.Hp = def.MaxHpOnFloor(floor);
            e.rng = new System.Random(seed);
            e.atkCd = 0.6f;
            switch (def.Behavior)
            {
                case EnemyBehavior.Erratic: e.bat = new BatFlight(def.BatFlight, e.rng); break;
                case EnemyBehavior.Charger: e.charger = new ChargerStateMachine(def.Charger); break;
                case EnemyBehavior.Ambusher: e.ambush = new AmbushState(def.ChaseRange); e.sr.color = new Color(1, 1, 1, 0f); break;
                case EnemyBehavior.Ranged: e.kite = def.CreateKite(); break;
                case EnemyBehavior.Puller: e.tongue = def.CreateTongue(); break;
            }
            return e;
        }

        private void OnEnable() { All.Add(this); }
        private void OnDisable() { All.Remove(this); }

        public void TakeDamage(float dmg, Vector2 from)
        {
            if (!CanBeHit) return;
            Hp -= dmg;
            flash = 0.12f;
            var away = ((Vector2)transform.position - from).normalized;
            Move(away * 0.5f);
            if (Hp <= 0) Die();
        }

        private void Die()
        {
            GameSession.State.Skills.OnEnemyKilled(Definition.Xp, Floor);
            // syrové maso (TODO 8): šance je v assetu nepřítele, hod stejnou funkcí jako otrava (FoodRules.Roll)
            if (Definition.MeatDropChance > 0 && config.rawMeat != null && FoodRules.Roll(Definition.MeatDropChance, rng))
            {
                var g = World.MakeSprite("RawMeat", config.rawMeat.Icon, transform.position, 5);
                var p = g.AddComponent<Pickup>(); p.item = config.rawMeat; p.player = player.transform;
            }
            if (mark != null) Destroy(mark);
            Destroy(gameObject);
        }

        private float Dist => Vector2.Distance(transform.position, player.transform.position);
        private Vector2 DirToPlayer => ((Vector2)(player.transform.position - transform.position)).normalized;

        /// <summary>Posun s omezením na vnitřek místnosti. Vrací true, když se narazilo na zeď.</summary>
        private bool Move(Vector2 delta)
        {
            Vector2 p = (Vector2)transform.position + delta;
            float margin = 0.5f;
            var clamped = new Vector2(Mathf.Clamp(p.x, bounds.xMin + margin, bounds.xMax - margin), Mathf.Clamp(p.y, bounds.yMin + margin, bounds.yMax - margin));
            transform.position = clamped;
            return (clamped - p).sqrMagnitude > 1e-6f;
        }

        private void Update()
        {
            if (!Active || player == null || player.IsDead) return;
            float dt = Time.deltaTime;
            atkCd -= dt;
            flash -= dt;
            bob += dt * 6f;
            if (ambush == null || !ambush.IsHidden)
                sr.color = flash > 0 ? new Color(1f, 0.6f, 0.6f) : Color.white;
            if (DirToPlayer.x != 0) sr.flipX = DirToPlayer.x > 0; // sprity hledí doleva

            switch (Definition.Behavior)
            {
                case EnemyBehavior.Erratic: TickBat(dt); break;
                case EnemyBehavior.Ambusher: TickAmbusher(dt); break;
                case EnemyBehavior.Charger: TickCharger(dt); break;
                case EnemyBehavior.Ranged: TickRanged(dt); break;
                case EnemyBehavior.Puller: TickPuller(dt); break;
                default: Chase(dt, Definition.Speed); break;
            }
        }

        private void Chase(float dt, float speed)
        {
            if (Dist > Definition.ChaseRange) return;
            if (Dist > BodyRadius * 1.1f) Move(DirToPlayer * speed * dt);
            ContactAttack();
        }

        private void ContactAttack()
        {
            if (atkCd > 0) return;
            if (Dist <= BodyRadius + Definition.AttackRange + 0.35f)
            {
                player.Hurt(Definition.DmgOnFloor(Floor));
                atkCd = Definition.AttackSpeed;
            }
        }

        private void TickBat(float dt)
        {
            bat.Tick(dt);
            if (bat.Phase == BatPhase.Flying && Dist <= Definition.ChaseRange)
            {
                // cik-cak: hlavní směr k hráči stočený o ±40°
                var dir = Quaternion.Euler(0, 0, 40f * bat.ZigZagSign) * (Vector3)DirToPlayer;
                Move((Vector2)dir * Definition.Speed * dt);
                transform.position += Vector3.up * (Mathf.Sin(bob) * 0.01f);
            }
            ContactAttack();
        }

        private void TickAmbusher(float dt)
        {
            ambush.Update(Dist);
            if (ambush.IsHidden) return;
            if (ambush.JustEmerged) { sr.color = Color.white; lungeTimer = 0.25f; dirLock = DirToPlayer; GameSession.Say("A snake lunges out!"); }
            if (lungeTimer > 0) { lungeTimer -= dt; Move(dirLock * Definition.Speed * 3f * dt); ContactAttack(); return; }
            Chase(dt, Definition.Speed);
        }

        private void TickCharger(float dt)
        {
            charger.Update(dt, Dist);
            switch (charger.Phase)
            {
                case ChargerPhase.Idle:
                    sr.transform.rotation = Quaternion.identity;
                    if (Dist < Definition.ChaseRange * 0.6f) Move(DirToPlayer * Definition.Speed * dt);
                    break;
                case ChargerPhase.Telegraph:
                    dirLock = DirToPlayer;
                    if (mark == null) mark = World.MakeSprite("Telegraph", config.art.telegraphMark, transform.position, 1500);
                    mark.transform.position = transform.position + (Vector3)(dirLock * 1.3f);
                    mark.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(dirLock.y, dirLock.x) * Mathf.Rad2Deg - 90f);
                    sr.color = new Color(1f, 0.75f, 0.75f);
                    break;
                case ChargerPhase.Charge:
                    if (mark != null) { Destroy(mark); mark = null; }
                    if (Move(dirLock * Definition.ChargeSpeed * dt)) charger.NotifyWallHit();
                    if (Dist < BodyRadius + 0.35f && charger.RegisterPlayerHit()) player.Hurt(Definition.DmgOnFloor(Floor));
                    break;
                case ChargerPhase.Stunned:
                    if (mark != null) { Destroy(mark); mark = null; }
                    sr.transform.rotation = Quaternion.Euler(0, 0, 90f);
                    sr.color = new Color(0.7f, 0.9f, 1f);
                    break;
            }
        }

        private void TickRanged(float dt)
        {
            if (Dist > Definition.ChaseRange) return;
            switch (kite.Decide(Dist))
            {
                case KiteMove.Approach: Move(DirToPlayer * Definition.Speed * dt); break;
                case KiteMove.Retreat: Move(-DirToPlayer * Definition.Speed * dt); break;
            }
            if (kite.Tick(dt, Dist))
            {
                var g = World.MakeSprite("Web", config.art.webProjectile, transform.position, 1600);
                var w = g.AddComponent<WebProjectile>();
                w.velocity = DirToPlayer * WebSpeed; w.player = player; w.bounds = new Rect(bounds.x - 1, bounds.y - 1, bounds.width + 2, bounds.height + 2);
            }
            ContactAttack();
        }

        private void TickPuller(float dt)
        {
            if (Dist > Definition.ChaseRange) return;
            if (tongue.Update(dt, Dist, false))
            {
                var dir = DirToPlayer;
                var g = World.MakeSprite("Tongue", config.art.tongue, transform.position + (Vector3)(dir * 1.0f), 1600, null, false);
                g.transform.localScale = new Vector3(Dist / 0.15f, World.SpriteScale, 1);
                g.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
                g.transform.position = transform.position + (Vector3)(dir * Dist * 0.5f);
                g.AddComponent<TimedVisual>().life = 0.25f;
                player.Pull((Vector2)transform.position + dir * 0.9f);
                GameSession.Say("The toad's tongue pulls you in!");
            }
            else if (tongue.Phase != TonguePhase.Windup)
            {
                if (Dist > BodyRadius * 1.1f) Move(DirToPlayer * Definition.Speed * dt);
            }
            else sr.color = new Color(1f, 0.85f, 0.4f);
            ContactAttack();
        }
    }
}
