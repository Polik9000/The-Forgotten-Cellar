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
        private GameConfig Config => GameSession.Config;
        private PlayerDefinition character;

        public SpriteRenderer Renderer => sr;
        public GameArt Art => art;
        public bool FacesLeft => sr.sprite == spriteLeft && spriteLeft != spriteRight;
        /// <summary>O kolik je tělo při chůzi zrovna nadhozené (dlaždice).</summary>
        public float WalkBob { get; private set; }
        /// <summary>Sekundy od posledního úderu.</summary>
        public float SinceAttack => lastCooldown - attackCd;
        private float lastCooldown = AttackCooldown;
        /// <summary>Kolik zbývá do dalšího úderu (1 = právě udeřil, 0 = může).</summary>
        public float CooldownShare => Mathf.Clamp01(attackCd / Mathf.Max(0.01f, lastCooldown));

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
            pc.Abilities = go.AddComponent<PlayerAbilities>();
            pc.Abilities.Init(pc, config);
            PlayerShieldView.Create(pc);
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

        public void Pull(Vector2 target)
        {
            if (evade > 0) return; // uprostřed úskoku ho jazyk mine
            pullTarget = target; pullTimer = 0.25f * (1f - GameSession.Power(AbilityId.FirmStance));
        }

        private readonly StunStatus stun = new StunStatus();
        public bool IsStunned => stun.IsActive;
        /// <summary>Pevný postoj omráčení zkrátí.</summary>
        public void Stun(float seconds) => stun.Apply(seconds * (1f - GameSession.Power(AbilityId.FirmStance)));

        public PlayerAbilities Abilities { get; private set; }
        /// <summary>Kam teď hráč míří (jednotkový směr).</summary>
        public Vector2 AimDir { get; private set; } = Vector2.down;
        /// <summary>Kam míří myš ve světě, null = míří se samo na nejbližšího.</summary>
        public Vector2? AimPoint { get; private set; }
        /// <summary>Kudy smí letět jeho střely (startovní místnost patra), null = kamkoli.</summary>
        public Func<Rect?> ShotCage { get; set; }
        public bool HoldsRanged => GameSession.Stats.WeaponKind != WeaponKind.Melee;
        public bool IsMoving => MoveDir != Vector2.zero;
        /// <summary>Kam právě jde (jednotkový směr), nula = stojí.</summary>
        public Vector2 MoveDir { get; private set; }

        private Vector2 dash;
        private float dashTimer, evade;
        public bool IsDashing => dashTimer > 0;

        /// <summary>Rychlý přesun (úskok, odskok): po tu dobu hráče nic nezasáhne a pohyb neovládá.</summary>
        public void Dash(Vector2 dir, float speed, float seconds, float safeSeconds)
        {
            dash = dir.normalized * speed;
            dashTimer = seconds;
            evade = Mathf.Max(evade, safeSeconds);
        }

        /// <summary>Propadl se: rána bez ohledu na obranu a návrat na pevnou zem.</summary>
        public void FallAndReturn(float damage, Vector2 to, float dazed)
        {
            HurtTrue(damage, "chasm");
            if (IsDead) return;
            rb.linearVelocity = Vector2.zero;
            rb.position = to;
            transform.position = to;
            pullTimer = dashTimer = 0f;
            Stun(dazed);
            invuln = Mathf.Max(invuln, HurtInvulnerability);
        }

        /// <summary>Přesune hráče jinam (dveře, cesta mezi dvorkem a vesnicí).</summary>
        public void Place(Vector2 to)
        {
            rb.linearVelocity = Vector2.zero;
            rb.position = to;
            transform.position = to;
        }

        /// <summary>Obnoví životy nejvýš do plných a vrátí, kolik jich přibylo.</summary>
        public static float Heal(float hp) => GameSession.Heal(hp);

        /// <summary>Kdo hráči naposledy ubral HP (Id nepřítele, "hunger", "poison"); příčina smrti pro playtest log.</summary>
        public string LastDamageSource { get; private set; } = "unknown";
        public System.Func<PlayerCommands, PlayerCommands> PracticeInput { get; set; }

        /// <summary>Zásah od nepřítele. Vrací true, když hráč poškození skutečně utržil (ne při nesmrtelnosti po zásahu).</summary>
        /// <param name="from">Odkud rána přišla: kryt zastaví jen rány zepředu.</param>
        /// <param name="by">Kdo udeřil zblízka (trny mu část vrátí).</param>
        public bool Hurt(float raw, string source = "unknown", Vector2? from = null, EnemyController by = null, bool trainsDefense = true, string attack = "contact")
        {
            if (IsDead || Invulnerable || GameSession.NoDamage || invuln > 0 || evade > 0) return false;
            bool blocked = from.HasValue && Abilities.Blocks(from.Value);
            // síla rány vůči tomu, co ten nepřítel dává běžně; střela bez pána je lehčí
            if (blocked)
            {
                Abilities.ShieldTakes(by != null ? Mathf.Clamp(raw / Mathf.Max(0.1f, by.Damage), 0.5f, 2f) : 0.5f);
                Abilities.Parry(by);
            }
            float back = !blocked && from.HasValue && by != null ? BackHit(from.Value) : 1f;
            raw *= back;
            float dmg = Mathf.Max(blocked ? 0f : 1f, raw * (blocked ? 1f - GameSession.Power(AbilityId.Block) : 1f) - GameSession.Stats.Defense); // placeholder vzorec: docs číslo pro obranu nedefinují
            dmg = Abilities.Absorb(dmg);
            Abilities.OnStruck(by);
            if (dmg <= 0)
            {
                // rána skončila na štítu: cvičí obranu stejně jako zásah, ale nic neubere
                float xp = trainsDefense ? GameSession.AwardHit(source, by) : 0f;
                PlaytestLogger.PlayerHit(source, attack, 0f, blocked, back > 1f, xp);
                invuln = HurtInvulnerability * 0.5f;
                return false;
            }
            if (GameSession.PlayerHp - dmg <= 0 && Abilities.LastStand()) dmg = Mathf.Max(0f, GameSession.PlayerHp - 1f);
            GameSession.PlayerHp -= dmg;
            LastDamageSource = source;
            GameEvents.RaisePlayerHurt(dmg, source);
            float trained = trainsDefense ? GameSession.AwardHit(source, by) : 0f;
            PlaytestLogger.PlayerHit(source, attack, dmg, blocked, back > 1f, trained);
            invuln = HurtInvulnerability;
            flash = 0.2f;
            if (GameSession.PlayerHp <= 0) Die();
            return true;
        }

        /// <summary>Rána do zad bolí víc. Na telefonu se míří samo, tam by za to hráč nemohl.</summary>
        private float BackHit(Vector2 from)
        {
            if (!AimPoint.HasValue || Vector2.Dot((from - (Vector2)transform.position).normalized, AimDir) > -0.35f) return 1f;
            DamageText.Show(transform.position + Vector3.up * 1.6f, Loc.T("From behind!"), DamageText.Bad);
            return Config.skills.HurtFromBehind;
        }

        /// <summary>Smrt: hráč padne na zem a zešedne, o zbytek (pravidla, návrat do vesnice) se stará DungeonBootstrap.</summary>
        private void Die()
        {
            PlaytestLogger.Trace(this, dying: true);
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
            if (IsDead || Invulnerable || GameSession.NoDamage) return;
            GameSession.PlayerHp -= dmg;
            LastDamageSource = source;
            GameEvents.RaisePlayerHurt(dmg, source);
            PlaytestLogger.PlayerHit(source, source, dmg, false, false, 0f);
            flash = 0.15f;
            if (GameSession.PlayerHp <= 0) Die();
        }

        private void Update()
        {
            if (IsDead) return;
            attackCd -= Time.deltaTime;
            invuln -= Time.deltaTime;
            evade -= Time.deltaTime;
            dashTimer -= Time.deltaTime;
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
            if (PracticeInput != null) cmd = PracticeInput(cmd);

            Vector2 mv = Vector2.ClampMagnitude(cmd.move, 1f);
            MoveDir = mv.sqrMagnitude > 0.01f ? mv.normalized : Vector2.zero;
            TakeAim(cmd);
            Abilities.Tick(Time.deltaTime, cmd);
            if (Abilities.Blocking) Facing = AimDir;
            else if (mv.sqrMagnitude > 0.01f && SinceAttack >= SwingTime) Facing = mv.normalized;
            float speed = character.MoveSpeed * GameSession.State.Skills.SpeedMultiplier * (1f + GameSession.Stats.Runes.Speed) * Mathf.Lerp(GameSession.Slow.SpeedMultiplier, 1f, GameSession.Power(AbilityId.LightFoot)) * Abilities.SpeedMultiplier;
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
            else if (dashTimer > 0) rb.linearVelocity = dash;
            else rb.linearVelocity = mv * speed;

            // Tobiasova kresba nemá snímky chůze: při pohybu se tělo jen lehce houpe, otáčí se mezi SR a SL.
            if (Mathf.Abs(Facing.x) > 0.1f) sr.sprite = Facing.x < 0 ? spriteLeft : spriteRight;
            bool walking = mv.sqrMagnitude > 0.01f;
            animT = walking ? animT + Time.deltaTime * 14f : 0f;
            WalkBob = walking ? Mathf.Abs(Mathf.Sin(animT)) * 0.07f : 0f;
            ApplyBodyOffset();
            body.localPosition += new Vector3(0, WalkBob, 0);
            AnimateBody();

            if (cmd.hotbar > 0) GameSession.State.Inventory.SelectHotbar(cmd.hotbar);
            if (cmd.hotbarStep != 0) GameSession.State.Inventory.StepHotbar(cmd.hotbarStep);
            if (cmd.toggleInventory) InventoryToggled?.Invoke();
            if (cmd.interact && NearestInteractable != null) NearestInteractable.onUse?.Invoke();
            if (cmd.attack) UseHeld();
            PlaytestLogger.Trace(this);
        }

        /// <summary>
        /// Levé tlačítko nebo mezerník použije, co hráč drží (vybraný slot hotbaru, jako v Minecraftu): jídlo sní, lektvar vypije,
        /// zbraní udeří. S prázdnou rukou nebo s výbavou v ruce udeří pěstí.
        /// </summary>
        private void UseHeld()
        {
            var held = GameSession.State.Inventory.SelectedHotbarItem;
            if (held != null && ThrownBomb.IsBomb(held, Config.village))
            {
                if (!GameSession.State.IsOnRun) { GameSession.Say(Loc.T("Take bombs down into the dungeon.")); return; }
                if (attackCd > 0f || Abilities.HandsBusy) return;
                var target = ThrownBomb.Landing(transform.position, AimDir, AimPoint, Config.village.bombRange);
                if (!ThrownBomb.Throw(Config, this, target)) return;
                GameSession.State.Inventory.Remove(SlotRef.Hotbar(GameSession.State.Inventory.SelectedHotbar - 1));
                attackCd = 0.5f;
                return;
            }
            if (held != null && (held.Type == ItemType.Food || held.Type == ItemType.Consumable))
            {
                if (held.HealAmount > 0 && IsCursed) { GameSession.Say(Loc.T("The curse keeps you from healing.")); return; }
                GameSession.UseSelected();
            }
            else if (attackCd <= 0 && !Abilities.HandsBusy) Attack();
        }

        /// <summary>Kletba kultisty: dokud trvá, nic hráče nevyléčí.</summary>
        public bool IsCursed => GameSession.IsCursed;

        /// <summary>Kam míří: na myš, bez ní na nejbližšího nepřítele v dostřelu, jinak kam jde.</summary>
        private void TakeAim(PlayerCommands cmd)
        {
            AimPoint = cmd.hasAim ? cmd.aimPoint : (Vector2?)null;
            Vector2 here = transform.position, to = Facing;
            if (AimPoint.HasValue) to = AimPoint.Value - here;
            else
            {
                var near = Hittables.Nearest(here, AutoAimRange, h => !LineOfSight.Blocked(here, h.Position));
                if (near != null) to = (Vector2)near.Position - here;
            }
            if (to.sqrMagnitude > 0.01f) AimDir = to.normalized;
        }
        private const float AutoAimRange = 9f;

        /// <summary>Pauza mezi útoky zbraní, kterou drží.</summary>
        private float WeaponCooldown
        {
            get
            {
                var held = GameSession.State.Inventory.HeldWeapon;
                float baseCd = held != null && held.AttackCooldown > 0 ? held.AttackCooldown : AttackCooldown;
                return baseCd * GameSession.State.Skills.CooldownMultiplier(GameSession.Stats.WeaponKind);
            }
        }

        public void Attack()
        {
            attackCd = lastCooldown = Mathf.Max(WeaponCooldown / GameSession.Slow.AttackMultiplier(GameSession.Power(AbilityId.LightFoot)), Abilities.ShieldedAttackPause);
            Abilities.LowerShield();
            GameEvents.RaisePlayerAttacked();
            if (GameSession.HoldsDagger && GameSession.Slow.IsActive)
            {
                GameSession.Slow.Clear();
                DamageText.Show(transform.position + Vector3.up * 1.6f, Loc.T("Cut free!"), DamageText.Good);
            }
            Swing(HoldsRanged ? SwingKind.Shoot : SwingKind.Stab);
            if (HoldsRanged) { LookAt(AimDir); Abilities.ShootWeapon(); }
            else Strike(1f, false);
        }

        // ---------------- pohyb těla při úderu ----------------

        public enum SwingKind { Stab, Heavy, Spin, Shoot, Cast, Bash }
        public SwingKind LastSwing { get; private set; }
        private float swingAge = 10f, staggerLeft;
        private static float LengthOf(SwingKind kind) => kind == SwingKind.Stab ? SwingTime : kind == SwingKind.Spin ? 0.3f : kind == SwingKind.Cast ? 0.25f : 0.2f;
        /// <summary>Průběh úderu 0–1 pro kresbu, 1 = žádný neběží.</summary>
        public float SwingProgress => Mathf.Clamp01(swingAge / LengthOf(LastSwing));
        public void Swing(SwingKind kind) { LastSwing = kind; swingAge = 0f; }

        /// <summary>Těžký úder do prázdna: hráč zavrávorá a chvíli nic nezmůže.</summary>
        public void Stagger(float seconds)
        {
            staggerLeft = seconds;
            Stun(seconds);
        }

        /// <summary>Výpad těla při úderu, zapření při napřahování a vrávorání.</summary>
        private void AnimateBody()
        {
            swingAge += Time.deltaTime;
            staggerLeft -= Time.deltaTime;
            Vector2 lean = Vector2.zero;
            float p = SwingProgress, hit = p < 1f ? Mathf.Sin(p * Mathf.PI) : 0f;
            switch (LastSwing)
            {
                case SwingKind.Shoot: lean = Facing * (-0.07f * hit); break;
                case SwingKind.Cast: lean = Vector2.up * (0.08f * hit); break;
                case SwingKind.Spin: break;
                case SwingKind.Heavy: case SwingKind.Bash: lean = Facing * (0.3f * hit); break;
                default: lean = Facing * (0.16f * hit); break;
            }
            if (Abilities.HeavyCharge > 0f) lean = Facing * (-0.16f * Abilities.HeavyCharge);
            body.localPosition += (Vector3)lean;
            transform.rotation = Quaternion.Euler(0, 0, staggerLeft > 0f ? Mathf.Sin(Time.time * 18f) * 9f : 0f);
        }

        private void LookAt(Vector2 dir)
        {
            Facing = dir;
            if (Mathf.Abs(Facing.x) > 0.1f) sr.sprite = Facing.x < 0 ? spriteLeft : spriteRight;
        }

        /// <summary>Úder zblízka: všichni před hráčem (nebo při otočce kolem něj).</summary>
        /// <param name="power">Násobič poškození (těžký úder).</param>
        /// <param name="interruptStun">Koho rána zastihne v nápřahu, toho přeruší a na tolik sekund omráčí (0 = ne).</param>
        /// <returns>True, když rána aspoň do něčeho narazila (i do štítu).</returns>
        public bool Strike(float power, bool allAround, float extraReach = 0f, float interruptStun = 0f)
        {
            // Zaměřit nejbližšího nepřítele v dosahu (auto-aim), jinak směr chůze.
            IHittable target = null;
            float best = AttackReach + extraReach;
            foreach (var e in Hittables.All)
            {
                if (!e.CanBeHit) continue;
                float d = Vector2.Distance(transform.position, e.Position) - e.ExtraReach;
                if (d < best && e.InTheOpen(transform.position)) { best = d; target = e; }
            }
            if (target != null)
            {
                LookAt(((Vector2)(target.Position - transform.position)).normalized);
            }
            // i s lukem nebo holí v ruce se dá praštit, ale jen pěstí
            float dmg = (HoldsRanged ? PlayerStats.UnarmedDamage : GameSession.Stats.HitDamage) * power * Abilities.MeleeBonus();
            var runes = Abilities.MeleeEffects(GameSession.Stats.Runes);
            bool hurtSomebody = false, touched = false;
            foreach (var e in Hittables.Copy())
            {
                if (!e.CanBeHit) continue;
                Vector2 to = e.Position - transform.position;
                if (to.magnitude > AttackReach + extraReach + e.ExtraReach || (!allAround && Vector2.Dot(to.normalized, Facing) <= -0.2f) || !e.InTheOpen(transform.position)) continue;
                touched = true;
                var enemy = e as EnemyController;
                float share = enemy != null && !HoldsRanged ? enemy.BackstabMultiplier : 1f;
                // nejdřív přerušit: po ráně už nemusí žít, a co ho zastihlo v nápřahu, se počítá před ní
                bool stopped = interruptStun > 0f && enemy != null && enemy.Interrupt(interruptStun);
                if (stopped && enemy.Definition.IsBoss) Achievements.Grant(AchievementId.WrongMoment);
                if (stopped) DamageText.Show(e.Position + Vector3.up * 1.4f, Loc.T("Interrupted!"), DamageText.Good);
                else if (share > 1f) DamageText.Show(e.Position + Vector3.up * 1.4f, "×" + share.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture), DamageText.Good);
                hurtSomebody |= e.TakeDamage(dmg * share, transform.position, SkillId.Melee, runes);
            }
            if (hurtSomebody)
            {
                Abilities.ResolveMelee();
                GameSession.HealByHit();
            }
            for (int i = allAround ? 1 : 4; i <= 4; i++)
            {
                var around = (Vector2)(Quaternion.Euler(0, 0, 90f * i) * Facing);
                var ring = World.MakeSprite("Slash", art.slash, transform.position + (Vector3)(around * 0.9f) + Vector3.up * 0.5f, 2000, null);
                ring.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(around.y, around.x) * Mathf.Rad2Deg - 90f);
                ring.AddComponent<TimedVisual>().life = SwingTime;
            }
            return touched;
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
