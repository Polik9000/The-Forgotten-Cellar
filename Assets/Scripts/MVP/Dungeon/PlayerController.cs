using System;
using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>Hráč: pohyb, použití věci v ruce (útok, jídlo, lektvar), interakce. Vzhled a rychlost určuje postava. Vstup přes IPlayerInput.</summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerController : MonoBehaviour
    {
        public const float AttackReach = 1.7f;
        public const float AttackCooldown = 0.4f;
        /// <summary>Délka úderu (s): tak dlouho je vidět seknutí a hráč míří zbraní na cíl, i když zrovna couvá.</summary>
        public const float SwingTime = 0.14f;
        public const float HurtInvulnerability = 0.5f;
        private static readonly Color StunnedColor = new Color(1f, 0.95f, 0.4f);

        public IPlayerInput Input { get; set; }
        public bool InputEnabled { get; set; } = true;
        /// <summary>Hráč odchází z patra: v posledním snímku před načtením scény ho už nic nesmí zabít.</summary>
        public bool Invulnerable { get; set; }
        public Vector2 Facing { get; private set; } = Vector2.down;
        public Interactable NearestInteractable { get; private set; }
        public bool IsDead { get; private set; }

        public event Action Died;
        public event Action InventoryToggled;

        /// <summary>Zloděj Tobiasovy kresby má výšku asi 1,85 dlaždice a 0,6 dlaždice na šířku (jako ve scéně Hra).</summary>
        private const float BodyHeightTiles = 1.85f;
        /// <summary>Kořen leží ve středu kolize u nohou (0,3 nad zemí), aby kolize seděla na osu 1 dlaždici široké chodby.</summary>
        private const float RootAboveFeet = 0.3f;

        private Rigidbody2D rb;
        private SpriteRenderer sr;
        private Transform body;
        private Sprite spriteRight, spriteLeft;
        private float bodyScale, bodyWidthUnits;
        private float attackCd, invuln, animT, flash, pullTimer;
        private Vector2 pullTarget, lastPosition;
        private GameArt art;
        private PlayerDefinition character;

        public SpriteRenderer Renderer => sr;
        public bool FacesLeft => sr.sprite == spriteLeft && spriteLeft != spriteRight;
        /// <summary>O kolik je tělo při chůzi zrovna nadhozené (dlaždice).</summary>
        public float WalkBob { get; private set; }
        /// <summary>Sekundy od posledního úderu.</summary>
        public float SinceAttack => AttackCooldown - attackCd;

        public static PlayerController Create(GameConfig config, Vector2 pos, IPlayerInput input)
        {
            var art = config.art;
            var go = new GameObject("Player");
            go.transform.position = pos;
            var rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0; rb.freezeRotation = true; rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            var col = go.AddComponent<CircleCollider2D>();
            col.radius = 0.3f;
            col.offset = Vector2.zero;
            var pc = go.AddComponent<PlayerController>();
            pc.art = art;
            pc.character = GameSession.Character != null ? GameSession.Character : config.characters[0];
            pc.Input = input;
            pc.rb = rb;
            pc.BuildBody();
            var ys = go.AddComponent<YSort>();
            ys.anchor = go.transform;
            HeldItemView.Create(pc);
            return pc;
        }

        /// <summary>Sprite postavy je potomek posunutý podle pivotu tak, aby stála nohama na zemi a středem šířky na kořeni.</summary>
        private void BuildBody()
        {
            spriteRight = character.SpriteRight;
            spriteLeft = character.SpriteLeft;
            var bg = new GameObject("Body");
            body = bg.transform;
            body.SetParent(transform, false);
            sr = bg.AddComponent<SpriteRenderer>();
            sr.sprite = spriteRight;
            // měřítko podle výšky spritu v jednotkách (PPU 100), šířka z poměru stran
            float h = spriteRight.rect.height / spriteRight.pixelsPerUnit;
            bodyScale = BodyHeightTiles / h;
            bodyWidthUnits = spriteRight.rect.width / spriteRight.pixelsPerUnit * bodyScale;
            body.localScale = Vector3.one * bodyScale;
            // YSort potřebuje renderer, který už existuje: napojení v Create
            ApplyBodyOffset();
        }

        private void ApplyBodyOffset()
        {
            // pivot (0,0): spodní levý roh spritu; noha na středu šířky
            var pivot = spriteRight.pivot / spriteRight.pixelsPerUnit * bodyScale;
            body.localPosition = new Vector3(-bodyWidthUnits * 0.5f + (pivot.x - 0f), -RootAboveFeet + (pivot.y - 0f), 0);
        }

        private void Awake()
        {
            if (rb == null) rb = GetComponent<Rigidbody2D>();
        }

        public void Pull(Vector2 target) { pullTarget = target; pullTimer = 0.25f; }

        private readonly StunStatus stun = new StunStatus();
        public bool IsStunned => stun.IsActive;
        public void Stun(float seconds) => stun.Apply(seconds);

        /// <summary>Kdo hráči naposledy ubral HP (Id nepřítele, "hunger", "poison"); příčina smrti pro playtest log.</summary>
        public string LastDamageSource { get; private set; } = "unknown";

        /// <summary>Zásah od nepřítele. Vrací true, když hráč poškození skutečně utržil (ne při nesmrtelnosti po zásahu).</summary>
        public bool Hurt(float raw, string source = "unknown")
        {
            if (IsDead || Invulnerable || invuln > 0) return false;
            float dmg = Mathf.Max(1f, raw - GameSession.Stats.Defense); // placeholder vzorec: docs číslo pro obranu nedefinují
            GameSession.PlayerHp -= dmg;
            LastDamageSource = source;
            GameEvents.RaisePlayerHurt(dmg, source);
            GameSession.AwardHit();
            invuln = HurtInvulnerability;
            flash = 0.2f;
            if (GameSession.PlayerHp <= 0) Die();
            return true;
        }

        /// <summary>Smrt: hráč padne na zem a zešedne, o zbytek (pravidla, návrat do vesnice) se stará DungeonBootstrap.</summary>
        private void Die()
        {
            GameSession.PlayerHp = 0;
            IsDead = true;
            rb.linearVelocity = Vector2.zero;
            transform.rotation = Quaternion.Euler(0, 0, 90);
            sr.color = new Color(0.5f, 0.5f, 0.55f);
            Died?.Invoke();
        }

        /// <summary>Přímé poškození bez obrany (hlad, jed).</summary>
        public void HurtTrue(float dmg, string source = "unknown")
        {
            if (IsDead || Invulnerable) return;
            GameSession.PlayerHp -= dmg;
            LastDamageSource = source;
            GameEvents.RaisePlayerHurt(dmg, source);
            flash = 0.15f;
            if (GameSession.PlayerHp <= 0) Die();
        }

        private void Update()
        {
            if (IsDead) return;
            attackCd -= Time.deltaTime;
            invuln -= Time.deltaTime;
            flash -= Time.deltaTime;
            sr.color = flash > 0 ? new Color(1f, 0.4f, 0.4f) : Color.white;
            if (invuln > 0 && flash <= 0) sr.color = new Color(1, 1, 1, (Mathf.FloorToInt(Time.time * 20) % 2 == 0) ? 0.5f : 1f);

            stun.Tick(Time.deltaTime);
            if (stun.IsActive && flash <= 0) sr.color = Mathf.FloorToInt(Time.time * 10) % 2 == 0 ? StunnedColor : Color.white;

            var cmd = Input != null ? Input.Poll() : default;
            if (!InputEnabled || GameSession.UiBlocksInput) cmd = new PlayerCommands { toggleInventory = cmd.toggleInventory };
            // omráčený nechodí, neútočí a nic neotevře; inventář a výběr v hotbaru mu zůstanou
            if (stun.IsActive) cmd = new PlayerCommands { toggleInventory = cmd.toggleInventory, hotbar = cmd.hotbar, hotbarStep = cmd.hotbarStep };

            NearestInteractable = Interactable.Nearest(transform.position);

            Vector2 mv = Vector2.ClampMagnitude(cmd.move, 1f);
            if (mv.sqrMagnitude > 0.01f && SinceAttack >= SwingTime) Facing = mv.normalized;
            float speed = character.MoveSpeed * GameSession.State.Skills.SpeedMultiplier * (1f + GameSession.Stats.Runes.Speed) * GameSession.Slow.SpeedMultiplier;
            // skutečně ujitá dráha: kdo jde proti zdi nebo ho táhne ropucha, nic se nenaučí
            Vector2 here = transform.position;
            if (pullTimer <= 0 && mv.sqrMagnitude > 0.01f) GameSession.AwardWalk(Mathf.Min(Vector2.Distance(here, lastPosition), speed * Time.deltaTime));
            lastPosition = here;
            if (pullTimer > 0)
            {
                pullTimer -= Time.deltaTime;
                Vector2 pull = pullTarget - (Vector2)transform.position;
                if (pull.magnitude < 0.25f) pullTimer = 0; // je u ropuchy, dál by kolem cíle jen cukal
                rb.linearVelocity = pull.normalized * 14f;
            }
            else rb.linearVelocity = mv * speed;

            // Tobiasova kresba nemá snímky chůze: při pohybu se tělo jen lehce houpe, otáčí se mezi SR a SL.
            if (Mathf.Abs(Facing.x) > 0.1f) sr.sprite = Facing.x < 0 ? spriteLeft : spriteRight;
            bool walking = mv.sqrMagnitude > 0.01f;
            animT = walking ? animT + Time.deltaTime * 14f : 0f;
            WalkBob = walking ? Mathf.Abs(Mathf.Sin(animT)) * 0.07f : 0f;
            ApplyBodyOffset();
            body.localPosition += new Vector3(0, WalkBob, 0);

            if (cmd.hotbar > 0) GameSession.State.Inventory.SelectHotbar(cmd.hotbar);
            if (cmd.hotbarStep != 0) GameSession.State.Inventory.StepHotbar(cmd.hotbarStep);
            if (cmd.toggleInventory) InventoryToggled?.Invoke();
            if (cmd.interact && NearestInteractable != null) NearestInteractable.onUse?.Invoke();
            if (cmd.attack) UseHeld();
        }

        /// <summary>
        /// Levé tlačítko nebo mezerník použije, co hráč drží (vybraný slot hotbaru, jako v Minecraftu): jídlo sní, lektvar vypije,
        /// zbraní udeří. S prázdnou rukou nebo s výbavou v ruce udeří pěstí.
        /// </summary>
        private void UseHeld()
        {
            var held = GameSession.State.Inventory.SelectedHotbarItem;
            if (held != null && (held.Type == ItemType.Food || held.Type == ItemType.Consumable)) GameSession.UseSelected();
            else if (attackCd <= 0) Attack();
        }

        public void Attack()
        {
            attackCd = AttackCooldown;
            GameEvents.RaisePlayerAttacked();
            // Zaměřit nejbližšího nepřítele v dosahu (auto-aim), jinak směr chůze.
            IHittable target = null;
            float best = AttackReach;
            foreach (var e in Hittables.All)
            {
                if (!e.CanBeHit) continue;
                float d = Vector2.Distance(transform.position, e.Position) - e.ExtraReach;
                if (d < best) { best = d; target = e; }
            }
            if (target != null)
            {
                Facing = ((Vector2)(target.Position - transform.position)).normalized;
                if (Mathf.Abs(Facing.x) > 0.1f) sr.sprite = Facing.x < 0 ? spriteLeft : spriteRight;
            }
            float dmg = GameSession.Stats.HitDamage;
            var runes = GameSession.Stats.Runes;
            bool hurtSomebody = false;
            foreach (var e in Hittables.Copy())
            {
                if (!e.CanBeHit) continue;
                Vector2 to = e.Position - transform.position;
                if (to.magnitude <= AttackReach + e.ExtraReach && Vector2.Dot(to.normalized, Facing) > -0.2f) hurtSomebody |= e.TakeDamage(dmg, transform.position, false, runes);
            }
            if (hurtSomebody) GameSession.HealByHit();
            var fx = World.MakeSprite("Slash", art.slash, transform.position + (Vector3)(Facing * 0.9f) + Vector3.up * 0.5f, 2000, null);
            fx.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(Facing.y, Facing.x) * Mathf.Rad2Deg - 90f);
            fx.AddComponent<TimedVisual>().life = SwingTime;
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
