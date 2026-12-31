using System.Collections.Generic;
using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>
    /// Schopnosti hráče v boji (A8): co má na pravém tlačítku a na druhé klávese, jejich přebití, mana a pasivní bonusy, které se
    /// projeví při útoku a zásahu. Čísla jsou v AbilityDefinition assetech; pasivní bonusy mimo boj čte GameSession.Power.
    /// </summary>
    public class PlayerAbilities : MonoBehaviour
    {
        /// <summary>Odkud letí střela: kousek před tělem, ve výšce rukou.</summary>
        private const float MuzzleForward = 0.35f, ArrowSpeed = 13f, SpellSpeed = 9f;
        private const float CastPause = 0.25f;

        private PlayerController player;
        private GameConfig config;
        private readonly Dictionary<AbilityId, float> readyAt = new Dictionary<AbilityId, float>();
        private readonly List<PlayerTrap> traps = new List<PlayerTrap>();
        private float clock, busy, heavyIn = -1f, stillFor, sinceSpell = 100f, counterFor, shield, shieldFor, lightFor, regen;
        private bool lastStandUsed;
        private readonly BlockLower lowered = new BlockLower();
        private ShieldStamina stamina;
        private float linkedUntil, shieldRaisedAt;
        private bool heldShieldLastFrame;
        public bool HitLinked => clock < linkedUntil;
        /// <summary>Kolik štít ještě vydrží (0–1). Kdo blok ovládá jako mistr, tomu se nerozbije.</summary>
        public float ShieldShare => Has(AbilityId.Block) && !GameSession.Mastered(AbilityId.Block) ? stamina.Share : 1f;
        public bool ShieldBroken => stamina.Broken && !GameSession.Mastered(AbilityId.Block);
        /// <summary>Jak daleko je nápřah těžkého úderu (0 = nenapřahuje se).</summary>
        public float HeavyCharge => heavyIn > 0f ? 1f - Mathf.Clamp01(heavyIn / Def(AbilityId.HeavyStrike).Duration) : 0f;

        /// <summary>Štít zastavil ránu.</summary>
        public void ShieldTakes(float blows)
        {
            if (GameSession.Character.Id == "knight") linkedUntil = clock + 1.5f;
            bool broke = !GameSession.Mastered(AbilityId.Block) && stamina.Take(blows);
            GameEvents.RaiseShieldStruck(broke);
            if (!broke) return;
            PlaytestLogger.Detail("shield", "state=broken");
            Blocking = false;
            GameSession.Say(UiInput.Touch ? Loc.T("Your shield broke! It will mend in a moment.") : Loc.T("Your shield broke! Let go of it for a while."));
        }
        /// <summary>Poslední vzdor už na tomhle patře zachránil život (drží se i v uložené hře).</summary>
        public bool LastStandUsed { get => lastStandUsed; set => lastStandUsed = value; }

        public bool Blocking { get; private set; }
        public bool Sprinting { get; private set; }
        /// <summary>Kouzlo Světlo svítí (poloměr v dlaždicích, 0 = nesvítí).</summary>
        public float LightRadius => lightFor > 0 ? Def(AbilityId.Light).Range : 0f;
        /// <summary>Kolik ještě magický štít pohltí.</summary>
        public float Shield => shieldFor > 0 ? shield : 0f;
        /// <summary>Napřahuje nebo právě kouzlil: zbraní teď neudeří. Kryt útoku nebrání, jen se při něm spustí.</summary>
        public bool HandsBusy => heavyIn > 0 || busy > 0;

        /// <summary>Útok spustí kryt (doba je Duration schopnosti Block): po tu dobu rány dopadnou celé, pak se sám zvedne.</summary>
        public void LowerShield()
        {
            lowered.Lower(Def(AbilityId.Block).Duration);
            Blocking = false;
        }
        /// <summary>Hráč drží (nebo má zapnutý) blok, i když je kryt kvůli úderu zrovna dole.</summary>
        public bool WantsBlock { get; private set; }
        /// <summary>Nejkratší pauza mezi údery zpoza štítu: stejně dlouho je kryt dole jako nahoře. Jinak by se při drženém útoku vůbec nezvedl.</summary>
        public float ShieldedAttackPause => WantsBlock ? 2f * Def(AbilityId.Block).Duration : 0f;
        public float SpeedMultiplier => Blocking ? Def(AbilityId.Block).Range : heavyIn > 0 ? 0.4f : Sprinting ? 1f + Def(AbilityId.Sprint).Power
            : GameSession.HasPath("Runner") && HitLinked ? 1.2f : 1f;

        private SpriteRenderer crosshair;

        public void Init(PlayerController p, GameConfig cfg)
        {
            player = p; config = cfg;
            stamina = cfg.skills.CreateShield(GameSession.HasTrophyReward("knight_bone") ? cfg.village.trophyShieldBlows : 0f);
            crosshair = World.MakeSprite("Crosshair", cfg.art.crosshair, p.transform.position, 6000).GetComponent<SpriteRenderer>();
            crosshair.enabled = false;
        }

        private void OnDestroy() { if (crosshair != null) Destroy(crosshair.gameObject); }

        /// <summary>Kdo hraje s myší, vidí zaměřovač pořád: míří se i úderem a krytem.</summary>
        private void LateUpdate()
        {
            crosshair.enabled = player.AimPoint.HasValue && !GameSession.UiOpen && !player.IsDead && Time.timeScale > 0f;
            if (crosshair.enabled) crosshair.transform.position = player.AimPoint.Value;
        }

        private AbilityDefinition Def(AbilityId id) => config.skills.Ability(id);
        private static bool Has(AbilityId id) => GameSession.Knows(id);
        private static float Power(AbilityId id) => GameSession.Power(id);
        private Vector2 Pos => transform.position;

        /// <summary>Kolik zbývá do přebití (0–1, 0 = připravená).</summary>
        public float CooldownLeft(AbilityId id)
        {
            var d = Def(id);
            return d == null || d.Cooldown <= 0 || !readyAt.TryGetValue(id, out float at) ? 0f : Mathf.Clamp01((at - clock) / CooldownOf(d));
        }

        /// <summary>Mistrovský úskok (umí ho od začátku a nechal si zvednout strop) se přebije dřív.</summary>
        private float CooldownOf(AbilityDefinition a) => a.Id == AbilityId.Dodge && GameSession.Mastered(a.Id) ? a.Cooldown * config.skills.MasterDodgeCooldown : a.Cooldown;

        public void Tick(float dt, PlayerCommands cmd)
        {
            clock += dt;
            lowered.Tick(dt);
            busy -= dt; sinceSpell += dt; counterFor -= dt; shieldFor -= dt; lightFor -= dt;
            stillFor = player.IsMoving ? 0f : stillFor + dt;
            GameSession.TickMana(dt);
            if (Has(AbilityId.Regeneration) && !player.IsCursed && GameSession.State.IsOnRun)
            {
                regen += dt;
                if (regen >= Def(AbilityId.Regeneration).Duration) { regen = 0; PlayerController.Heal(Power(AbilityId.Regeneration)); }
            }
            if (heavyIn > 0 && player.IsStunned) heavyIn = -1f; // omráčený ho nedokončí
            if (heavyIn > 0 && (heavyIn -= dt) <= 0)
            {
                player.Swing(PlayerController.SwingKind.Heavy);
                bool hit = player.Strike(Power(AbilityId.HeavyStrike), false, Def(AbilityId.HeavyStrike).Range, config.skills.HeavyInterruptStun);
                PlaytestLogger.Detail("heavy_strike", hit ? "result=hit" : "result=miss");
                if (!hit) player.Stagger(config.skills.HeavyMissStun);
            }

            var book = GameSession.State.Abilities;
            Blocking = Sprinting = WantsBlock = false;
            Use(book.Slot(0), cmd.ability, cmd.abilityHeld);
            Use(book.Slot(1), cmd.spell, cmd.spellHeld);
            if (Blocking && !heldShieldLastFrame) shieldRaisedAt = clock;
            heldShieldLastFrame = Blocking;
            bool broken = ShieldBroken;
            stamina.Tick(dt, WantsBlock);
            if (broken && !ShieldBroken) PlaytestLogger.Detail("shield", "state=repaired");
        }

        private void Use(AbilityId? id, bool pressed, bool held)
        {
            if (id == null) return;
            var a = Def(id.Value);
            if (a.Kind == AbilityKind.Hold)
            {
                WantsBlock |= held && a.Id == AbilityId.Block;
                Blocking = WantsBlock && heavyIn <= 0 && !lowered.IsLowered && !ShieldBroken;
                Sprinting |= held && a.Id == AbilityId.Sprint && player.IsMoving;
                return;
            }
            if (!pressed || busy > 0 || heavyIn > 0 || CooldownLeft(a.Id) > 0) return;
            if (GameSession.Mana.Value < GameSession.ManaCost(a)) { GameSession.Say(Loc.T("Not enough mana.")); return; }
            if (!Cast(a)) return;
            string role = GameSession.Character.Id;
            if ((role == "thief" && a.Id == AbilityId.Dodge) || (role == "archer" && a.Id == AbilityId.Backstep)
                || (role == "mage" && a.Id == AbilityId.Fireball)) linkedUntil = clock + 1.5f;
            readyAt[a.Id] = clock + CooldownOf(a);
            if (a.Skill == SkillId.Magic) player.Swing(PlayerController.SwingKind.Cast);
            if (a.ManaCost > 0) GameSession.SpendMana(GameSession.ManaCost(a));
            if (a.Skill == SkillId.Magic) { sinceSpell = 0; busy = CastPause; }
            GameEvents.RaiseAbilityUsed(a.Key);
        }

        /// <summary>Provede schopnost. Vrací false, když to teď nejde (nic se nespotřebuje).</summary>
        private bool Cast(AbilityDefinition a)
        {
            switch (a.Id)
            {
                case AbilityId.Dodge:
                    player.Dash(player.IsMoving ? player.MoveDir : player.AimDir, a.Range / a.Duration, a.Duration, a.Duration + a.Power);
                    return true;
                case AbilityId.Backstep:
                    player.Dash(-player.AimDir, a.Range / a.Duration, a.Duration, a.Duration + a.Power);
                    return true;
                case AbilityId.HeavyStrike:
                    heavyIn = a.Duration;
                    return true;
                case AbilityId.Spin:
                    player.Swing(PlayerController.SwingKind.Spin);
                    player.Strike(a.Power, true, a.Range);
                    return true;
                case AbilityId.ShieldBash: return Bash(a);
                case AbilityId.PiercingShot:
                    if (GameSession.Stats.WeaponKind != WeaponKind.Bow) { GameSession.Say(Loc.T("You need a bow in your hand.")); return false; }
                    Shoot(player.AimDir, GameSession.Stats.HitDamage * a.Power, true);
                    return true;
                case AbilityId.LayTrap:
                    traps.RemoveAll(t => t == null);
                    if (traps.Count >= Mathf.RoundToInt(a.Range) + (GameSession.HasPath("Trapper") ? 1 : 0))
                    { Destroy(traps[0].gameObject); traps.RemoveAt(0); }
                    traps.Add(MakeTrap(config.art.snare, GameSession.Stats.HitDamage * a.Power, a.Duration, 0.8f, SkillId.Ranged, default));
                    return true;
                case AbilityId.IceTrap:
                    MakeTrap(config.art.iceTrap, GameSession.Stats.SpellPower * a.Power * Charge(), 0f, a.Range, SkillId.Magic, default(RuneEffects).And(slow: a.Duration));
                    return true;
                case AbilityId.Fireball:
                    var ball = Launch(config.art.fireball, SpellSpeed, a.Range, GameSession.Stats.SpellPower * a.Power * Charge(), SkillId.Magic, player.AimDir);
                    ball.blast = 1.4f;
                    ball.runes = ball.runes.And(burn: a.Duration * GameSession.Stats.SpellPower * (GameSession.HasPath("Firebinder") ? 1.3f : 1f));
                    return true;
                case AbilityId.ChainLightning: return Lightning(a);
                case AbilityId.Heal:
                    if (player.IsCursed) { GameSession.Say(Loc.T("The curse keeps you from healing.")); return false; }
                    if (GameSession.PlayerHp >= GameSession.Stats.MaxHp) { GameSession.Say(Loc.T("You are already at full health.")); return false; }
                    PlayerController.Heal(a.Power * GameSession.State.Skills.DamageMultiplier(WeaponKind.Staff) * Charge());
                    return true;
                case AbilityId.Light:
                    lightFor = a.Duration;
                    return true;
                case AbilityId.MagicShield:
                    shield = a.Power * GameSession.State.Skills.DamageMultiplier(WeaponKind.Staff) * Charge();
                    shieldFor = a.Duration;
                    return true;
                default: return false;
            }
        }

        // ---------------- střelba ----------------

        /// <summary>Výstřel zbraní v ruce: šíp, nebo slabý výboj z hole (manu nestojí).</summary>
        public void ShootWeapon()
        {
            float dmg = GameSession.Stats.HitDamage;
            if (GameSession.Stats.WeaponKind == WeaponKind.Staff)
            {
                var held = GameSession.State.Inventory.HeldWeapon;
                bool linked = HitLinked && GameSession.Character.Id == "mage";
                var bolt = Launch(config.art.magicBolt, SpellSpeed, held.Range, dmg * CritRoll() * (linked ? 1.25f : 1f), SkillId.Magic, player.AimDir);
                if (GameSession.HasPath("Frostweaver")) bolt.runes = bolt.runes.And(slow: 0.25f);
                if (linked) linkedUntil = clock;
                return;
            }
            if (Has(AbilityId.Aiming) && stillFor >= Def(AbilityId.Aiming).Duration) dmg *= 1f + Power(AbilityId.Aiming);
            if (GameSession.HasPath("Sniper") && stillFor >= 0.75f) dmg *= 1.15f;
            Shoot(player.AimDir, dmg, false);
            if (Has(AbilityId.DoubleShot) && GameSession.Rng.NextDouble() < Power(AbilityId.DoubleShot))
                Shoot(Quaternion.Euler(0, 0, 7f) * player.AimDir, dmg, false);
        }

        private void Shoot(Vector2 dir, float damage, bool pierce)
        {
            float range = GameSession.State.Inventory.HeldWeapon.Range * GameSession.State.Skills.RangeMultiplier;
            var shot = Launch(config.art.arrow, ArrowSpeed, range, damage * CritRoll(), SkillId.Ranged, dir);
            shot.pierce = pierce;
            if (Has(AbilityId.PoisonArrows) && GameSession.Rng.NextDouble() < Power(AbilityId.PoisonArrows))
                shot.runes = shot.runes.And(poison: Def(AbilityId.PoisonArrows).Range * GameSession.Stats.HitDamage);
            if (GameSession.HasTrophyReward("mother_fang") && GameSession.Rng.NextDouble() < config.village.trophyPoisonChance)
                shot.runes = shot.runes.And(poison: config.village.trophyPoisonPerSecond);
            if (HitLinked && GameSession.Character.Id == "archer")
            {
                shot.runes = shot.runes.And(slow: 0.25f);
                linkedUntil = clock;
            }
        }

        private PlayerProjectile Launch(Sprite sprite, float speed, float range, float damage, SkillId by, Vector2 dir)
        {
            var go = World.MakeSprite("Shot", sprite, transform.position + (Vector3)(dir * MuzzleForward), 1600);
            go.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
            var p = go.AddComponent<PlayerProjectile>();
            p.velocity = dir * speed; p.range = range; p.damage = damage; p.by = by; p.runes = GameSession.Stats.Runes;
            p.cage = player.ShotCage?.Invoke();
            p.Landed = hurt => { if (hurt) GameSession.HealByHit(); };
            return p;
        }

        private PlayerTrap MakeTrap(Sprite sprite, float damage, float stun, float radius, SkillId by, RuneEffects effects)
        {
            var t = World.MakeSprite("PlayerTrap", sprite, transform.position, -20).AddComponent<PlayerTrap>();
            t.damage = damage; t.stun = stun; t.radius = radius; t.by = by; t.runes = effects;
            return t;
        }

        private bool Lightning(AbilityDefinition a)
        {
            Vector2 from = Pos + Vector2.up * 0.5f, look = player.AimDir;
            float dmg = GameSession.Stats.SpellPower * a.Power * Charge();
            var hit = new HashSet<IHittable>();
            // první cíl je ten, na který hráč míří, pak blesk skáče na nejbližší další
            var next = Hittables.Nearest(Pos, a.Range, h => Vector2.Dot(((Vector2)h.Position - Pos).normalized, look) > 0.6f && !LineOfSight.Blocked(Pos, h.Position));
            if (next == null) { GameSession.Say(Loc.T("Nobody there to strike.")); return false; }
            for (int jumps = Mathf.RoundToInt(a.Duration); next != null && jumps > 0; jumps--)
            {
                Vector2 at = next.Position;
                Beam(from, at);
                hit.Add(next);
                next.TakeDamage(dmg, from, SkillId.Magic);
                from = at;
                next = Hittables.Nearest(at, a.Range * 0.6f, h => !hit.Contains(h) && !LineOfSight.Blocked(at, h.Position));
            }
            return true;
        }

        private void Beam(Vector2 from, Vector2 to)
        {
            var d = to - from;
            var g = World.MakeSprite("Lightning", config.art.lightning, (from + to) * 0.5f, 1700, null, false);
            g.transform.localScale = new Vector3(d.magnitude / 0.15f, World.SpriteScale, 1);
            g.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            g.AddComponent<TimedVisual>().life = 0.25f;
        }

        private bool Bash(AbilityDefinition a)
        {
            player.Swing(PlayerController.SwingKind.Bash);
            foreach (var h in Hittables.Copy())
            {
                Vector2 to = h.Position - transform.position;
                if (!h.CanBeHit || to.magnitude > a.Range + h.ExtraReach || Vector2.Dot(to.normalized, player.AimDir) < 0.3f || !h.InTheOpen(transform.position)) continue;
                h.TakeDamage(GameSession.Stats.HitDamage * a.Power, transform.position, SkillId.Melee);
                if (h is EnemyController e)
                {
                    if (!e.Definition.IsBoss && e.Hp > 0f) e.Move(to.normalized * 1.5f);
                    e.Stun(a.Duration);
                }
            }
            var fx = World.MakeSprite("Bash", config.art.slash, transform.position + (Vector3)(player.AimDir * 0.9f) + Vector3.up * 0.5f, 2000);
            fx.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(player.AimDir.y, player.AimDir.x) * Mathf.Rad2Deg - 90f);
            fx.AddComponent<TimedVisual>().life = 0.2f;
            return true;
        }

        /// <summary>Nabité kouzlo: kdo si dal mezi kouzly pauzu, má další silnější.</summary>
        private float Charge() => Has(AbilityId.ChargedSpell) && sinceSpell >= Def(AbilityId.ChargedSpell).Duration ? 1f + Power(AbilityId.ChargedSpell) : 1f;

        // ---------------- pasivní bonusy v boji ----------------

        private static float CritRoll() => Crit.Roll(GameSession.Rng, Power(AbilityId.CritChance), Power(AbilityId.CritBonus));

        /// <summary>Násobič úderu zblízka: kritický zásah a protiútok po ráně.</summary>
        public float MeleeBonus()
        {
            float bonus = CritRoll();
            if (GameSession.HasPath("Berserker") && GameSession.PlayerHp < GameSession.Stats.MaxHp * 0.5f) bonus *= 1.2f;
            if (HitLinked && (GameSession.Character.Id == "knight" || GameSession.Character.Id == "thief"))
                bonus *= GameSession.HasPath("Shadow") ? 1.4f : 1.2f;
            if (counterFor > 0) { bonus *= 1f + Power(AbilityId.Counterattack); counterFor = 0; }
            return bonus;
        }

        /// <summary>Krvácení: část úderů zblízka nechá ránu, která dál ubírá.</summary>
        public RuneEffects MeleeEffects(RuneEffects runes) =>
            Has(AbilityId.Bleeding) && GameSession.Rng.NextDouble() < Power(AbilityId.Bleeding)
                ? runes.And(bleed: Def(AbilityId.Bleeding).Range * GameSession.Stats.HitDamage) : runes;

        /// <summary>Zastaví kryt ránu z tohohle místa? Kryje půlkruh ve směru, kam hráč míří.</summary>
        public bool Blocks(Vector2 from) => Blocking && Vector2.Dot((from - Pos).normalized, player.AimDir) > 0f;

        public void ResolveMelee()
        {
            if (GameSession.Character.Id == "knight" || GameSession.Character.Id == "thief" && !GameSession.HasPath("Runner"))
                linkedUntil = clock;
        }

        public void Parry(EnemyController enemy)
        {
            if (enemy != null && GameSession.HasPath("Guardian") && clock - shieldRaisedAt <= 0.22f) enemy.Stun(0.65f);
        }

        /// <summary>Magický štít pohltí, co unese, a vrátí zbytek.</summary>
        public float Absorb(float damage)
        {
            if (shieldFor <= 0) return damage;
            float taken = Mathf.Min(shield, damage);
            shield -= taken;
            if (shield <= 0) shieldFor = 0;
            return damage - taken;
        }

        /// <summary>Hráč dostal ránu nebo ji zastavil: otevře se protiútok a trny ji vrátí.</summary>
        public void OnStruck(EnemyController by)
        {
            if (Has(AbilityId.Counterattack)) counterFor = Def(AbilityId.Counterattack).Duration;
            if (by != null && Has(AbilityId.Thorns)) by.TakeDamage(Power(AbilityId.Thorns) + GameSession.Stats.Defense * 0.5f, transform.position, SkillId.Melee);
        }

        /// <summary>Poslední vzdor: jednou za patro rána, která by zabila, nechá hráči poslední život.</summary>
        public bool LastStand()
        {
            if (lastStandUsed || !Has(AbilityId.LastStand)) return false;
            lastStandUsed = true;
            GameSession.Say(Loc.T("Last stand! You refuse to fall."));
            return true;
        }
    }
}
