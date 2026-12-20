using System;
using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>Hráč (Kryštof): pohyb, útok na blízko, použití předmětu, interakce. Vstup přes IPlayerInput.</summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerController : MonoBehaviour
    {
        public const float AttackReach = 1.7f;
        public const float AttackCooldown = 0.4f;
        public const float HurtInvulnerability = 0.5f;

        public IPlayerInput Input { get; set; }
        public bool InputEnabled { get; set; } = true;
        public Vector2 Facing { get; private set; } = Vector2.down;
        public Interactable NearestInteractable { get; private set; }
        public bool IsDead { get; private set; }

        public event Action Died;
        public event Action InventoryToggled;

        private Rigidbody2D rb;
        private SpriteRenderer sr;
        private Sprite idle, move;
        private Sprite[] frames;
        private float attackCd, invuln, animT, flash, pullTimer;
        private Vector2 pullTarget;
        private GameArt art;

        public SpriteRenderer Renderer => sr;

        public static PlayerController Create(GameConfig config, Vector2 pos, IPlayerInput input)
        {
            var art = config.art;
            var go = World.MakeSprite("Player", art.player, pos, 0);
            go.AddComponent<YSort>();
            var rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0; rb.freezeRotation = true; rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            var col = go.AddComponent<CircleCollider2D>();
            col.radius = 0.28f / World.SpriteScale * 1f; // poloměr v lokálním prostoru (scale ≈ 6.67)
            col.offset = new Vector2(0, -0.25f / World.SpriteScale);
            var pc = go.AddComponent<PlayerController>();
            pc.art = art;
            pc.Input = input;
            pc.BuildFrames(art);
            return pc;
        }

        private void BuildFrames(GameArt a)
        {
            idle = a.player;
            move = a.playerMove;
            // Pás 2 snímků 15x15 v jednom PNG; řez se dělá za běhu, aby šel PNG přepsat bez ruční práce v editoru.
            frames = move != null ? SpriteStrip.Slice(move, 15) : new[] { idle };
        }

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            sr = GetComponent<SpriteRenderer>();
        }

        public void Pull(Vector2 target) { pullTarget = target; pullTimer = 0.25f; }

        public void Hurt(float raw)
        {
            if (IsDead || invuln > 0) return;
            float dmg = Mathf.Max(1f, raw - GameSession.Stats.Defense); // placeholder vzorec: docs číslo pro obranu nedefinují
            GameSession.PlayerHp -= dmg;
            GameSession.State.Skills.OnPlayerHit();
            invuln = HurtInvulnerability;
            flash = 0.2f;
            if (GameSession.PlayerHp <= 0)
            {
                GameSession.PlayerHp = 0;
                IsDead = true;
                rb.linearVelocity = Vector2.zero;
                Died?.Invoke();
            }
        }

        /// <summary>Přímé poškození bez obrany (hlad, jed).</summary>
        public void HurtTrue(float dmg)
        {
            if (IsDead) return;
            GameSession.PlayerHp -= dmg;
            flash = 0.15f;
            if (GameSession.PlayerHp <= 0) { GameSession.PlayerHp = 0; IsDead = true; rb.linearVelocity = Vector2.zero; Died?.Invoke(); }
        }

        private void Update()
        {
            if (IsDead) return;
            attackCd -= Time.deltaTime;
            invuln -= Time.deltaTime;
            flash -= Time.deltaTime;
            sr.color = flash > 0 ? new Color(1f, 0.4f, 0.4f) : Color.white;
            if (invuln > 0 && flash <= 0) sr.color = new Color(1, 1, 1, (Mathf.FloorToInt(Time.time * 20) % 2 == 0) ? 0.5f : 1f);

            var cmd = Input != null ? Input.Poll() : default;
            if (!InputEnabled || GameSession.UiOpen) cmd = new PlayerCommands { toggleInventory = cmd.toggleInventory };

            NearestInteractable = Interactable.Nearest(transform.position);

            Vector2 mv = Vector2.ClampMagnitude(cmd.move, 1f);
            if (mv.sqrMagnitude > 0.01f) Facing = mv.normalized;
            float speed = GameSession.Config.player.MoveSpeed * GameSession.Slow.SpeedMultiplier;
            if (pullTimer > 0)
            {
                pullTimer -= Time.deltaTime;
                rb.linearVelocity = (pullTarget - (Vector2)transform.position).normalized * 14f;
            }
            else rb.linearVelocity = mv * speed;

            // animace chůze
            if (mv.sqrMagnitude > 0.01f && frames.Length > 1)
            {
                animT += Time.deltaTime * 8f;
                sr.sprite = frames[Mathf.FloorToInt(animT) % frames.Length];
            }
            else sr.sprite = idle;
            if (Mathf.Abs(Facing.x) > 0.1f) sr.flipX = Facing.x < 0;

            if (cmd.hotbar > 0) GameSession.State.Inventory.SelectHotbar(cmd.hotbar);
            if (cmd.toggleInventory) InventoryToggled?.Invoke();
            if (cmd.use) GameSession.UseSelected();
            if (cmd.interact && NearestInteractable != null) NearestInteractable.onUse?.Invoke();
            if (cmd.attack && attackCd <= 0) Attack();
        }

        public void Attack()
        {
            attackCd = AttackCooldown;
            // Zaměřit nejbližšího nepřítele v dosahu (auto-aim), jinak směr chůze.
            EnemyController target = null;
            float best = AttackReach;
            foreach (var e in EnemyController.All)
            {
                if (!e.CanBeHit) continue;
                float d = Vector2.Distance(transform.position, e.transform.position);
                if (d < best) { best = d; target = e; }
            }
            if (target != null)
            {
                Facing = ((Vector2)(target.transform.position - transform.position)).normalized;
                sr.flipX = Facing.x < 0;
            }
            float dmg = Mathf.Max(1f, GameSession.Stats.AttackDamage);
            foreach (var e in EnemyController.AllCopy())
            {
                if (!e.CanBeHit) continue;
                Vector2 to = e.transform.position - transform.position;
                if (to.magnitude <= AttackReach && Vector2.Dot(to.normalized, Facing) > -0.2f) e.TakeDamage(dmg, transform.position);
            }
            var fx = World.MakeSprite("Slash", art.slash, transform.position + (Vector3)(Facing * 0.9f), 2000, null);
            fx.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(Facing.y, Facing.x) * Mathf.Rad2Deg - 90f);
            fx.AddComponent<TimedVisual>().life = 0.14f;
        }
    }

    /// <summary>Řez pásu snímků (PNG s okny vedle sebe) na sprity za běhu.</summary>
    public static class SpriteStrip
    {
        public static Sprite[] Slice(Sprite strip, int frameWidth)
        {
            var tex = strip.texture;
            int n = Mathf.Max(1, tex.width / frameWidth);
            var res = new Sprite[n];
            for (int i = 0; i < n; i++)
                res[i] = Sprite.Create(tex, new Rect(i * frameWidth, 0, frameWidth, tex.height), new Vector2(0.5f, 0.5f), strip.pixelsPerUnit);
            return res;
        }
    }
}
