using System.Collections.Generic;
using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>
    /// Nepřítel v kobce: HP, poškození, smrt (XP, drop masa), pohyb s ohledem na zdi, kontaktní útok a záblesk.
    /// Samotné chování řeší komponenta <see cref="EnemyBrain"/> (RatAI, BatAI, …) nad Core stavovými automaty.
    /// Čísla (HP, poškození, rychlosti, časy) jsou v EnemyDefinition assetu.
    /// Hlídkuje ve své místnosti; když hráče uvidí, jde za ním i chodbami do dalších místností (ne do startovní), po ztrátě se vrátí.
    /// Cestu hledá kolem překážek (<see cref="RoomArea"/>): doma v mřížce místnosti, jinde v mřížce patra.
    /// </summary>
    public class EnemyController : MonoBehaviour, IHittable
    {
        public static readonly List<EnemyController> All = new List<EnemyController>();
        public static List<EnemyController> AllCopy() => new List<EnemyController>(All);

        /// <summary>Poloměr, kterým nepřítel naráží do překážek. I u bosse: obří pavouk přes kamenné bloky přesahuje.</summary>
        private const float ProbeRadius = 0.3f;
        /// <summary>Jak blízko u sebe smí dva nepřátelé stát a jak rychle si uhýbají (dlaždice, dlaždice/s).</summary>
        private const float ShuffleSpeed = 2f;
        /// <summary>Rezerva k dosahu útoku: hráč je široký.</summary>
        private const float ReachPadding = 0.35f;
        private static readonly Color HitColor = new Color(1f, 0.6f, 0.6f);
        private static readonly Color StunnedColor = new Color(0.7f, 0.9f, 1f);
        private static readonly Color BurningColor = new Color(1f, 0.65f, 0.3f), PoisonedColor = new Color(0.65f, 1f, 0.5f), BleedingColor = new Color(0.85f, 0.3f, 0.3f), ChilledColor = new Color(0.6f, 0.85f, 1f);

        public EnemyDefinition Definition { get; private set; }
        /// <summary>Poloměr těla pro kontaktní zásah (jednotky = dlaždice), z assetu.</summary>
        public float Radius => Definition.BodyRadius;
        /// <summary>Poloměr běžného nepřítele, na který je nastavený dosah hráče.</summary>
        private const float NormalRadius = 0.55f;
        public float ExtraReach => Mathf.Max(0f, Radius - NormalRadius);
        public int Floor { get; private set; }
        public int RoomId { get; private set; }
        public int PackId { get; set; } = -1;
        public bool IsTomas { get; set; }
        public float Hp { get; private set; }
        /// <summary>Spočítá se jednou při vzniku: změna ladění za hry stojícím nepřátelům životy nemění, ani po uložení a načtení.</summary>
        public float MaxHp { get; private set; }
        private float? ownDamage;
        /// <summary>Jiná síla, než má v assetu (boss vyvolaný pánem zla). Životy se doplní do plných.</summary>
        public void SetStrength(float maxHp, float damage) { ownDamage = damage; MaxHp = maxHp * GameSession.Difficulty.Hp(Definition.IsBoss); Hp = MaxHp; }
        public void MaxHealthBonus(float multiplier) { MaxHp *= multiplier; Hp *= multiplier; }
        /// <summary>Síla jeho rány podle hloubky a obtížnosti.</summary>
        public float Damage => (ownDamage ?? Definition.DmgOnFloor(Floor)) * GameSession.Difficulty.Damage(Definition.IsBoss);
        /// <summary>Oživil ho hrobník: podruhé už za něj XP ani maso nejsou, jinak by šlo donekonečna sbírat.</summary>
        public bool Revived { get; private set; }
        /// <summary>Kolikátý nepřítel patra to je (pořadí ze seedu, kvůli uložené hře); −1 = přibyl až během hry.</summary>
        public int SpawnIndex { get; set; } = -1;
        /// <summary>Vrátí nepřítele do stavu z uložené hry.</summary>
        /// <param name="maxHp">Plné životy z uložené hry; 0 = starší save, platí ty spočítané při vzniku.</param>
        public void Restore(Vector2 at, float hp, float maxHp, bool revived, bool alerted, bool asleep = false)
        {
            IsAsleep = asleep && !alerted;
            // schovaný mimik se tváří jako truhla, uprostřed chodby by vypadal divně
            if (Definition.Behavior != EnemyBehavior.Mimic) transform.position = new Vector3(at.x, at.y, transform.position.z);
            if (maxHp > 0) MaxHp = maxHp;
            Hp = Mathf.Clamp(hp, 0.1f, MaxHp);
            Revived = revived;
            if (alerted) { awareness.Alert(); wasAlerted = true; }
            // kdo hráče honil mimo svou místnost, musí pokračovat, jinak by venku jen stál
            Active = Active || alerted || !AtHome;
        }
        /// <summary>Patro, do kterého patří (null v testech bez scény).</summary>
        public DungeonBootstrap Dungeon { get; set; }
        public bool Active { get; set; }
        /// <summary>Mřížka celého patra. Null (aréna bosse, testy bez patra) = nepřítel svou místnost neopustí.</summary>
        public RoomArea Roam { get; set; }
        public bool CanBeHit => !dead && Definition != null && (brain == null || brain.CanBeHit);
        /// <summary>Volá se v Die() před zničením objektu (boss tím uklízí arénu).</summary>
        public event System.Action<EnemyController> Died;

        public PlayerController Player => player;
        public GameConfig Config => config;
        /// <summary>Celá místnost nepřítele ve světových souřadnicích.</summary>
        public Rect Bounds => (Roam ?? area).Rect;
        public SpriteRenderer Renderer => sr;
        public System.Random Rng => rng;
        public EnemyBrain Brain => brain;
        public EnemyView View { get; private set; }
        public Vector3 Position => transform.position;
        /// <summary>Hoří po zásahu zbraní s runou Ohně (sliz se pak po smrti nerozdělí).</summary>
        public bool IsBurning => afflictions.IsBurning;
        public bool IsChilled => afflictions.IsChilled;

        private PlayerController player;
        private GameConfig config;
        private RoomArea area;
        private Vector2 home;
        private SpriteRenderer sr;
        private EnemyBrain brain;
        private readonly Afflictions afflictions = new Afflictions();
        private float atkCd, flash, edge;
        private Patrol patrol;
        private Awareness awareness;
        private bool wasAlerted, hurry;
        /// <summary>Jak daleko od okraje místnosti smí mít hlídka cíl. Hráč z chodby dosáhne 1,7, takže nesmí postávat u dveří.</summary>
        private const float PatrolInset = 2f;
        /// <summary>Loví hráče od začátku patra (útěk): neusne a po chvilce milosti za ním jde, kam až smí.</summary>
        public bool Hunts { get; private set; }
        private float huntIn;
        public void Hunt(float after)
        {
            Hunts = true;
            huntIn = after;
            if (brain != null) brain.OnHunt();
            IsAsleep = false;
        }
        /// <summary>Ví o hráči (vidí ho, nedávno viděl, nebo od něj dostal ránu).</summary>
        public bool IsAlerted => awareness.IsAlerted;
        /// <summary>
        /// Spí: nehlídkuje a hráče nevidí. Vzbudí ho rána, poplach smečky, nebo když někdo jde blízko něj; tichý krok pustí hráče
        /// až na dosah zbraně.
        /// </summary>
        public bool IsAsleep { get; private set; }
        public void FallAsleep()
        {
            if (Definition.IsBoss || Hunts || brain == null || !brain.Patrols || brain.PassesWalls) return;
            IsAsleep = true;
            SleepSign.Create(this);
        }

        /// <summary>Násobič rány zblízka od toho, o kom neví, nebo když se nemůže bránit. Bosse nikdo nepřekvapí.</summary>
        public float BackstabMultiplier => Definition.IsBoss || ((awareness.IsAlerted || Hunts) && !IsStunned) ? 1f
            : GameSession.HoldsDagger ? config.skills.BackstabDagger : config.skills.Backstab;

        private bool settled, dead;
        private System.Random rng;

        public static EnemyController Create(GameConfig config, EnemyDefinition def, int floor, int roomId, RoomArea area, Vector2 pos, PlayerController player, int seed)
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
            e.config = config; e.Definition = def; e.Floor = floor; e.RoomId = roomId; e.area = area; e.home = pos; e.player = player;
            e.View = EnemyView.Create(e, go.GetComponent<SpriteRenderer>());
            e.sr = e.View.Renderer;
            go.GetComponent<YSort>().SortBy(e.sr);
            // sprite nesmí přesahovat do zdi, takže střed drží od okraje místnosti půl šířky spritu
            e.edge = e.sr.sprite != null ? e.sr.sprite.bounds.extents.x * go.transform.lossyScale.x : 0.5f;
            e.MaxHp = def.MaxHpOnFloor(floor) * GameSession.Difficulty.Hp(def.IsBoss);
            e.Hp = e.MaxHp;
            e.rng = new System.Random(seed);
            // vlastní generátor: hlídkování nesmí posouvat hody (maso, netopýr), které se řídí seedem
            e.patrol = new Patrol(new System.Random(seed ^ 0x5f3759), config.patrolPauseMin, config.patrolPauseMax);
            e.atkCd = 0.6f;
            e.brain = go.GetComponent<EnemyBrain>();
            if (e.brain == null) e.brain = EnemyBrain.AddFor(go, def.Behavior);
            e.awareness = new Awareness(config.alertMemory);
            // Init až teď: mozek potřebuje definici, hráče, hranice a rng
            if (e.brain != null) e.brain.Init(e);
            return e;
        }

        /// <summary>Přivede do stejné místnosti dalšího nepřítele (menší sliz, oživený kostlivec), který hráče hned napadne.</summary>
        public EnemyController Spawn(EnemyDefinition def, Vector2 pos)
        {
            pos = FreeSpawnNear(Roam ?? area, pos, def.BodyRadius) ?? pos;
            var e = Create(config, def, Floor, RoomId, area, pos, player, rng.Next());
            e.Active = true;
            e.Hunts = Hunts;
            e.awareness.Alert(); // přivolaný v boji jde rovnou po hráči
            e.wasAlerted = true;
            e.Dungeon = Dungeon;
            e.Roam = Roam;
            e.home = home; // i ten, kdo vznikl v chodbě, patří do místnosti
            if (Dungeon != null) Dungeon.Enemies.Add(e);
            return e;
        }

        public static Vector2? FreeSpawnNear(RoomArea space, Vector2 desired, float radius)
        {
            bool Available(Vector2 at)
            {
                if (!space.IsFree(at)) return false;
                foreach (var other in All)
                    if (other != null && !other.dead && other.Definition != null &&
                        Vector2.Distance(at, other.transform.position) < radius + other.Radius) return false;
                return true;
            }

            if (Available(desired)) return desired;
            for (float distance = 0.5f; distance <= 3f; distance += 0.5f)
                for (int i = 0; i < 12; i++)
                {
                    float angle = i * Mathf.PI / 6f;
                    Vector2 at = desired + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;
                    if (Available(at)) return at;
                }
            return null;
        }

        /// <summary>Oživí padlého z jeho kostí s částí životů.</summary>
        public EnemyController Raise(BonePile bones, float hpFraction)
        {
            var e = Spawn(bones.Definition, bones.transform.position);
            e.Revived = true;
            e.Heal(hpFraction);
            Destroy(bones.gameObject);
            return e;
        }

        /// <summary>Doopravdy umře, i když má ještě životy nebo ho mozek držel při životě (rozbitá urna).</summary>
        public void Kill() => Die();

        /// <summary>Nejdřív za tolik sekund smí znovu zaútočit kontaktem.</summary>
        public void DelayAttack(float seconds) => atkCd = Mathf.Max(atkCd, seconds);

        /// <summary>Nastaví životy na část plných.</summary>
        public void Heal(float fraction) => Hp = MaxHp * fraction;

        public void RecoverHp(float amount)
        {
            if (!dead && Hp > 0f) Hp = Mathf.Min(MaxHp, Hp + amount);
        }

        private void OnEnable() { All.Add(this); Hittables.Register(this); }
        private void OnDisable() { All.Remove(this); Hittables.Unregister(this); }

        /// <summary>Čím dostal poslední ránu: tomu skillu patří XP, i když ho dorazí oheň nebo jed.</summary>
        private SkillId lastHitBy = SkillId.Melee;
        private readonly StunStatus stun = new StunStatus();
        public bool IsStunned => stun.IsActive;
        /// <summary>Omráčí ho (úder štítem, past). Boss se vzpamatuje dvakrát rychleji.</summary>
        public void Stun(float seconds) { if (brain == null || !brain.Unshakable) stun.Apply(Definition.IsBoss ? seconds * 0.5f : seconds); }

        /// <summary>Postavy mají střed u nohou, tělo sahá nahoru; ostatní jsou kreslení shora.</summary>
        public float Height => sr != null && sr.sprite != null && sr.sprite.pivot.y < sr.sprite.rect.height * 0.4f
            ? sr.sprite.bounds.max.y * transform.lossyScale.y - 0.3f : 0f;

        public bool TakeDamage(float dmg, Vector2 from, SkillId by = SkillId.Melee, RuneEffects runes = default)
            => TakeHit(dmg, from, by, runes, false);

        internal bool TakeBombDamage(float damage, Vector2 from) => TakeHit(damage, from, SkillId.Ranged, default, true);

        private bool TakeHit(float dmg, Vector2 from, SkillId by, RuneEffects runes, bool bomb)
        {
            // střela, která doletí po smrti hráče: výprava už skončila a není komu co připsat
            if (!CanBeHit || (player != null && player.IsDead)) return false;
            GameEvents.RaiseEnemyHit(Definition.Id);
            if (IsAsleep) Achievements.Grant(AchievementId.SweetDreams); // i střelou a kouzlem
            lastHitBy = by;
            if (brain != null && !(bomb && brain is SoldierAI)) dmg = brain.FilterDamage(dmg, from, by == SkillId.Magic);
            if (dmg <= 0) return false; // rána skončila na štítu
            if (GameSession.RuneRules != null) afflictions.Apply(runes, GameSession.RuneRules); // dřív než smrt: hořící sliz se nerozdělí
            flash = 0.12f;
            awareness.Alert();
            wasAlerted = true; // rána ze startovní místnosti: hned od dveří pryč
            Active = true;
            var away = ((Vector2)transform.position - from).normalized;
            Move(away * 0.5f);
            if (Definition.IsBoss && PlaytestLogger.Installed)
                PlaytestLogger.Detail("boss_hit", "boss=" + Definition.Id + " skill=" + by + " damage=" + PlaytestJournal.Num(Mathf.Min(Hp, dmg))
                    + " hp_after=" + PlaytestJournal.Num(Mathf.Max(0f, Hp - dmg)));
            Lose(dmg);
            return true;
        }

        private const float DropEvery = 0.3f;
        private float nextDrop;
        /// <summary>Kapka krve, která za krvácejícím zůstane na zemi.</summary>
        private void DropBlood()
        {
            nextDrop = DropEvery;
            var at = transform.position + new Vector3(Random.Range(-0.25f, 0.25f), Random.Range(-0.1f, 0.25f), 0f);
            var g = World.MakeSprite("Blood", config.art.pixel, at, -30, null, false);
            g.transform.localScale = Vector3.one * (Random.Range(0.08f, 0.15f) / config.art.pixel.bounds.size.x);
            g.GetComponent<SpriteRenderer>().color = new Color(0.5f, 0.03f, 0.05f);
            g.AddComponent<TimedVisual>().life = 1.6f;
        }

        /// <summary>
        /// Rána, kterou mu dala past nebo jiný nepřítel, když se honil za hráčem. Bosse ani toho, kdo o hráči neví, se to netýká;
        /// zabitý se počítá hráči.
        /// </summary>
        public bool HurtByOther(float dmg, bool canHitUnalerted = false)
        {
            if (!CanTakeHazardDamage(canHitUnalerted) || dmg <= 0f) return false;
            if (canHitUnalerted && brain is SnakeAI snake && !snake.CanBeHit) snake.OnHunt();
            if (canHitUnalerted && IsAsleep)
            {
                IsAsleep = false;
                Active = true;
                awareness.Alert();
            }
            flash = 0.12f;
            Lose(dmg);
            if (dead) Achievements.Grant(AchievementId.NotMyFault);
            return true;
        }

        public bool CanTakeHazardDamage(bool canHitUnalerted) =>
            !dead && Definition != null && !Definition.IsBoss
            && (CanBeHit || (canHitUnalerted && brain is SnakeAI))
            && (canHitUnalerted || IsAlerted || Hunts);

        public bool CanFall => CanBeHit && !Definition.IsBoss && !ThroughWalls && Definition.Behavior != EnemyBehavior.Erratic;

        public void FallIntoPit()
        {
            if (!CanFall) return;
            fellIntoPit = true;
            Hp = 0f;
            Die();
            Achievements.Grant(AchievementId.NotMyFault);
        }

        private bool fellIntoPit;
        private float answerBellUntil;
        private Vector2 bellAt;

        public void HearBell(Vector2 at, float seconds)
        {
            if (dead || Definition.IsBoss || Roam == null) return;
            IsAsleep = false;
            Active = true;
            bellAt = at;
            answerBellUntil = Time.time + seconds;
            if (brain is SnakeAI snake) snake.OnHunt();
        }

        private void Lose(float hp)
        {
            Hp -= hp;
            if (Hp <= 0 && (brain == null || !brain.SurvivesZeroHp())) Die();
        }

        /// <summary>Objekt zmizí až na konci snímku, do té doby ho může trefit ještě něco (rána a hoření naráz). Umřít smí jen jednou.</summary>
        private void Die()
        {
            if (dead) return;
            dead = true;
            if (IsTomas)
            {
                GameSession.State.Story.Hear("tomas_rested");
                GameSession.Speak(Loc.T("Tomas: Tell them I remembered my name."));
            }
            GameEvents.RaiseEnemyKilled(Definition.Id, Floor);
            if (Definition.Behavior == EnemyBehavior.Mimic) Achievements.Grant(AchievementId.NotAChest);
            if (!Revived)
            {
                GameSession.AwardKill(Definition.Xp * (fellIntoPit ? 0.5f : 1f), Definition.KillXpFloor(Floor), lastHitBy);
                GameSession.QuestKill(Definition);
            }
            if (brain != null) brain.OnDeath();
            if (!fellIntoPit && Definition.LeavesBones)
            {
                BonePile.Create(this);
                if (!Revived && (Definition.Behavior == EnemyBehavior.Shielded || Definition.Behavior == EnemyBehavior.Archer))
                    DangerZone.ScatterBones(this);
            }
            // syrové maso (TODO 8): šance je v assetu nepřítele, hod stejnou funkcí jako otrava (FoodRules.Roll)
            float meat = Mathf.Min(1f, Definition.MeatDropChance * (1f + GameSession.Power(AbilityId.Butcher)));
            if (!fellIntoPit && meat > 0 && config.rawMeat != null && FoodRules.Roll(meat, rng))
            {
                var g = World.MakeSprite("RawMeat", config.rawMeat.Icon, transform.position, 5);
                var p = g.AddComponent<Pickup>(); p.item = config.rawMeat; p.player = player;
            }
            if (!fellIntoPit && !Revived && Definition.CraftingDrop != null && FoodRules.Roll(Definition.CraftingDropChance, rng))
            {
                var item = Definition.CraftingDrop;
                var drop = World.MakeSprite("CraftingDrop", item.Icon, transform.position + Vector3.right * 0.3f, 6).AddComponent<Pickup>();
                drop.item = item;
                drop.player = player;
            }
            Died?.Invoke(this);
            Destroy(gameObject);
        }

        public float Dist => Vector2.Distance(transform.position, player.transform.position);
        public Vector2 DirToPlayer => ((Vector2)(player.transform.position - transform.position)).normalized;

        /// <summary>Hráč je v domovské místnosti tohoto nepřítele.</summary>
        public bool PlayerInHome => area.Contains(player.transform.position);
        /// <summary>Nepřítel je ve své místnosti.</summary>
        public bool AtHome => area.Contains(transform.position);
        /// <summary>Dá se za hráčem dojít: kamkoli po patře kromě startovní místnosti, bez patra jen ve vlastní místnosti.</summary>
        public bool CanFollow => PlayerInHome || (Roam != null && Roam.IsFree(player.transform.position));
        /// <summary>Hráč je dál než ChaseRange a nejde o boj v domovské místnosti (tam se i přes celou místnost bojuje normálně).</summary>
        public bool FarFromFight => !(PlayerInHome && AtHome) && Dist > Definition.ChaseRange;
        /// <summary>Je tam volno a smí tam?</summary>
        public bool CanStandAt(Vector2 p) => (Roam ?? area).IsFree(p);
        /// <summary>Hráč stojí v chodbě: tam se rozběhu uhnout nedá.</summary>
        public bool PlayerInCorridor => Roam != null && !World.InsideRoom(player.transform.position, World.GridOf(player.transform.position));

        /// <summary>Doma stačí malá mřížka místnosti, jinak se hledá po celém patře.</summary>
        private RoomArea GridTo(Vector2 goal) => Roam == null || (AtHome && area.Contains(goal)) ? area : Roam;

        private Vector2 Towards(Vector2 goal) => GridTo(goal).Steer(transform.position, goal, ProbeRadius);

        /// <summary>Kam teď jít: nejkratší cestou k hráči, a když se za ním nedá, zpátky na své místo. Nula = je na místě.</summary>
        public Vector2 PathDir
        {
            get
            {
                if (CanFollow) return Towards(player.transform.position);
                return Vector2.Distance(transform.position, home) < 0.1f ? Vector2.zero : Towards(home);
            }
        }

        /// <summary>Krok po cestě k hráči (nebo domů).</summary>
        public void Approach(float dt, float speed) => Move(PathDir * speed * dt);

        /// <summary>Krok po cestě k danému místu.</summary>
        public void WalkTo(Vector2 goal, float dt, float speed) => Move(Towards(goal) * speed * dt);

        /// <summary>Dosáhne na hráče útok s nápřahem? Přes zeď a sloup ne, jen duch.</summary>
        public bool InReach => Dist <= Radius + Definition.AttackRange + ReachPadding && HasClearLine;
        /// <summary>Mezi ním a hráčem nestojí zeď (nebo mu nevadí).</summary>
        public bool HasClearLine => (brain != null && brain.PassesWalls) || !LineOfSight.Blocked(transform.position, player.transform.position);
        /// <summary>Kdyby couvl, hráč by se mu schoval za roh.</summary>
        public bool LosesSightBackwards => LineOfSight.Blocked((Vector2)transform.position - DirToPlayer * 0.5f, player.transform.position);
        public bool ThroughWalls => brain != null && brain.PassesWalls;

        /// <summary>
        /// Posun v mezích patra (bez patra místnosti); podél překážek a okraje klouže. Vrací true, když do něčeho narazil.
        /// Kdo prochází zdmi (duch), jde kamkoli.
        /// </summary>
        public bool Move(Vector2 delta)
        {
            if (delta.sqrMagnitude < 1e-8f) return false;
            Vector2 start = transform.position;
            bool yields = (brain == null || !brain.Committed) && !IsBiting;
            Vector2 intended = delta.normalized;
            float step = delta.magnitude;
            if (yields && Time.time < giveWayUntil && Vector2.Dot(intended, giveWay) < -0.5f)
                delta = giveWay * step;
            else
            {
                lastIntent = intended;
                lastIntentAt = Time.time;
            }
            // vždy mřížka patra, když je: mřížka místnosti by toho, kdo je v chodbě, vrátila skokem dovnitř
            bool hit = false;
            Vector2 next = ThroughWalls ? start + delta : (Roam ?? area).Move(start, delta, ProbeRadius, edge, out hit);
            var blocker = CrowdBlocker(start, next);
            // Začni obcházet dřív, než se krysa zaklíní mezi dvěma sousedy.
            bool flanking = yields && Definition.Behavior == EnemyBehavior.Pack && !InReach && CanFollow
                && HasClearLine && !PlayerInCorridor && Vector2.Dot(delta.normalized, DirToPlayer) > 0.9f;
            if (flanking && blocker == null)
                blocker = CrowdBlocker(start, start + delta.normalized * Mathf.Min(Radius, Dist - Radius));
            if (blocker != null)
            {
                // První v chodbě pokračuje, další přibrzdí na kontaktu a počkají, až se uvolní místo.
                Vector2 direction = delta.normalized;
                // Krok kolmo na směr chůze mohl stále mířit dovnitř sousedova kruhu.
                // Tečna ke skutečné překážce nechá zadní řadu obejít přední.
                Vector2 normal = (start - (Vector2)blocker.transform.position).normalized;
                Vector2 side = new Vector2(normal.y, -normal.x);
                if (Vector2.Dot(side, direction) < 0f) side = -side;
                if (flanking && TryFlank(start, direction, side, step, out var around)) next = around;
                else if (yields && TryCrowdStep(start, side * step, out around)) next = around;
                else if (yields && TryCrowdStep(start, -side * step, out around)) next = around;
                else if (yields && ShouldYield(blocker, direction) && TryCrowdStep(start, -direction * step, out around))
                {
                    giveWay = -direction;
                    giveWayUntil = Time.time + 0.3f;
                    next = around;
                }
                else
                {
                    float low = 0f, high = 1f;
                    for (int i = 0; i < 6; i++)
                    {
                        float scale = (low + high) * 0.5f;
                        if (CrowdBlocker(start, Vector2.Lerp(start, next, scale)) == null) low = scale; else high = scale;
                    }
                    Vector2 clipped = (next - start) * low;
                    next = ThroughWalls ? start + clipped : (Roam ?? area).Move(start, clipped, ProbeRadius, edge, out _);
                }
            }
            transform.position = next;
            return hit;
        }

        // Za dvěma krysami už obě tečny vedou do souseda. Obejdi celou řadu
        // stejnou stranou i v dalších snímcích, dokud se přímá cesta neuvolní.
        private float flankUntil, flankSign;
        private bool TryFlank(Vector2 start, Vector2 forward, Vector2 side, float step, out Vector2 next)
        {
            Vector2 left = new Vector2(-forward.y, forward.x);
            if (Time.time >= flankUntil || Vector2.Dot(side, forward) > 0.55f) flankSign = Vector2.Dot(left, side) < 0 ? -1 : 1;
            flankUntil = Time.time + 0.35f;
            for (int i = 1; i <= 8; i++)
            {
                float angle = i * (Mathf.PI / 9f);
                Vector2 dir = forward * Mathf.Cos(angle) + left * (flankSign * Mathf.Sin(angle));
                if (CrowdBlocker(start, start + dir * Radius) == null && TryCrowdStep(start, dir * step, out next)) return true;
            }
            next = start;
            return false;
        }

        private Vector2 lastIntent, giveWay;
        private float lastIntentAt, giveWayUntil;

        private bool ShouldYield(EnemyController blocker, Vector2 direction)
        {
            if (Time.time - blocker.lastIntentAt > 0.12f || Vector2.Dot(direction, blocker.lastIntent) > -0.5f) return false;
            float distanceDifference = Dist - blocker.Dist;
            if (Mathf.Abs(distanceDifference) > 0.1f) return distanceDifference > 0f;
            return GetInstanceID() > blocker.GetInstanceID();
        }

        private bool TryCrowdStep(Vector2 start, Vector2 step, out Vector2 next)
        {
            next = ThroughWalls ? start + step : (Roam ?? area).Move(start, step, ProbeRadius, edge, out _);
            return (next - start).sqrMagnitude > step.sqrMagnitude * 0.25f && CrowdBlocker(start, next) == null;
        }

        private bool Airborne => !IsAsleep && (Definition.Behavior == EnemyBehavior.Erratic || (View != null && View.Lift > 0.1f));

        private bool SharesSpace(EnemyController other) =>
            other != null && other != this && other.Definition != null && !other.dead
            && (IsAsleep || other.IsAsleep || Airborne == other.Airborne) && (ThroughWalls == other.ThroughWalls);

        private EnemyController CrowdBlocker(Vector2 from, Vector2 to)
        {
            Vector2 path = to - from;
            float length = path.sqrMagnitude;
            if (length <= 1e-8f) return null;
            foreach (var other in All)
            {
                if (!SharesSpace(other)) continue;
                Vector2 offset = (Vector2)other.transform.position - from;
                float gap = Radius + other.Radius;
                float along = Mathf.Clamp01(Vector2.Dot(offset, path) / length);
                float minimum = Mathf.Min(offset.sqrMagnitude, gap * gap);
                if ((offset - path * along).sqrMagnitude < minimum - 1e-5f) return other;
            }
            return null;
        }

        /// <summary>Vytlačí živé nepřátele z překryvu po načtení staré výpravy nebo po přesunu kouzlem.</summary>
        private void KeepApart(float dt)
        {
            foreach (var other in All)
            {
                if (!SharesSpace(other)) continue;
                Vector2 away = transform.position - other.transform.position;
                float gap = away.magnitude;
                float space = Radius + other.Radius;
                if (gap >= space) continue;
                if (gap < 1e-3f) away = Quaternion.Euler(0, 0, rng.Next(360)) * Vector3.right;
                Move(away.normalized * Mathf.Min(space - gap, ShuffleSpeed * dt));
            }
        }

        private void Update()
        {
            if (Definition == null || player == null || player.IsDead) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            if (Hunts && (huntIn -= dt) <= 0f)
            {
                Active = true;
                if (CanFollow) awareness.Alert(); // do startovní místnosti za ním nesmí
            }
            // v cizí místnosti nikoho nehoní, ale je na ni vidět, tak nestojí jako socha
            if (!Active) { wasAlerted = false; PatrolStep(dt); return; }
            flash -= dt;
            float fromRunes = afflictions.Tick(dt);
            if (afflictions.IsBleeding && (nextDrop -= dt) <= 0f) DropBlood();
            if (fromRunes > 0 && CanBeHit)
            {
                Lose(fromRunes);
                if (Hp <= 0) return;
            }
            tickDt = dt *= afflictions.SpeedMultiplier; // Led zpomalí všechno: chůzi, nápřah i pauzy mezi útoky
            atkCd -= dt;
            if (brain == null) return;
            if (stun.IsActive)
            {
                stun.Tick(dt);
                biteLeft = 0f;
                sr.color = flash > 0 ? HitColor : StunnedColor;
                return;
            }
            bool sees = UpdateAwareness(dt);
            if (Time.time < answerBellUntil && !sees && !brain.Committed && !IsBiting)
            {
                if (Vector2.Distance(transform.position, bellAt) > 0.7f) WalkTo(bellAt, dt, Definition.Speed);
                return;
            }
            bool committed = brain.Committed || IsBiting, idle = !awareness.IsAlerted && !committed && brain.Patrols;
            if (!brain.OwnsColor) sr.color = afflictions.IsBurning ? BurningColor : afflictions.IsBleeding ? BleedingColor : afflictions.IsPoisoned ? PoisonedColor : afflictions.IsChilled ? ChilledColor : Color.white;
            // spí: ani mozek, který jinak jedná pořád (čertík, hrobník u kostí), nic nedělá
            if (IsAsleep)
            {
                if (flash > 0) sr.color = HitColor;
                return;
            }
            if (idle)
            {
                if (AtHome) PatrolStep(dt);
                else ReturnHome(dt);
            }
            else if (!sees && !InReach && !committed && brain.Patrols
                && (!brain.HandlesLostSight || Dist > Definition.ChaseRange))
            {
                // ví o něm, ale nevidí ho nebo je daleko: jde za ním (mozky by v tu chvíli jen stály)
                var dir = PathDir;
                if (Mathf.Abs(dir.x) > 0.1f) sr.flipX = dir.x > 0;
                Move(dir * Definition.Speed * dt);
                brain.OnPatrol(dir, dt);
            }
            else
            {
                if (DirToPlayer.x != 0 && !brain.Committed) sr.flipX = DirToPlayer.x > 0; // sprity hledí doleva
                brain.Tick(dt);
            }
            if (!brain.Committed && !IsBiting && awareness.IsAlerted) KeepApart(dt); // v klidu ne: místa smečky jsou blízko u sebe a přetahovala by se
            // až po mozku: zásah musí být vidět i na omráčeném psovi nebo bossovi v nápřahu
            if (flash > 0) sr.color = HitColor;
        }

        /// <summary>
        /// Zpozorní, když hráče vidí (dosah ChaseRange, nic nepřekáží). V klidu doma jen ve své místnosti, aby se nesběhlo celé patro;
        /// kdo už honí nebo je venku, vidí ho všude, kam za ním může. Smečka se svolá. V aréně bosse se neschová nikdo.
        /// Vrací true, když ho právě vidí.
        /// </summary>
        private bool UpdateAwareness(float dt)
        {
            if (IsAsleep)
            {
                if (!awareness.IsAlerted)
                {
                    float hears = config.wakeDistance * (1f - GameSession.Power(AbilityId.SilentStep));
                    if (!player.IsMoving || Dist > hears || !HasClearLine) return false;
                    awareness.Alert();
                }
                IsAsleep = false;
            }
            bool arena = Dungeon != null && Dungeon.IsBossArena;
            bool reachable = arena || (awareness.IsAlerted || !AtHome ? CanFollow : PlayerInHome);
            // tichý krok: kdo o hráči ještě neví, všimne si ho až zblízka
            float sight = Definition.ChaseRange * (awareness.IsAlerted ? 1f : 1f - GameSession.Power(AbilityId.SilentStep));
            bool sees = arena || (reachable && Dist <= sight && !LineOfSight.Blocked(transform.position, player.transform.position));
            awareness.Tick(dt, reachable, sees);
            if (sees && Definition.Behavior == EnemyBehavior.Pack)
                foreach (var other in All)
                    if (other.Active && other.RoomId == RoomId && other.Definition == Definition) other.awareness.Alert();
            // ztratil hráče: nepostává, kde skončil (třeba ve dveřích), ale hned jde jinam
            if (wasAlerted && !awareness.IsAlerted) { patrol.Restart(); hurry = true; }
            wasAlerted = awareness.IsAlerted;
            return sees;
        }

        /// <summary>Cesta z chodby nebo cizí místnosti zpátky domů.</summary>
        private void ReturnHome(float dt)
        {
            var dir = Towards(area.Rect.center);
            if (Mathf.Abs(dir.x) > 0.1f) sr.flipX = dir.x > 0;
            Move(dir * Definition.Speed * dt);
            brain.OnPatrol(dir, dt);
            patrol.Restart();
            hurry = true; // od dveří hned dál
        }

        /// <summary>Krok hlídky mezi náhodnými body místnosti.</summary>
        public void PatrolStep(float dt)
        {
            if (IsAsleep || brain == null || !brain.Patrols || patrol == null) return;
            var at = (Vector2)transform.position;
            float speed = hurry ? Definition.Speed : Mathf.Min(Definition.Speed, config.patrolSpeed);
            var dir = Vector2.zero;
            var r = area.Rect;
            if (speed > 0 && patrol.Tick(dt, at.x, at.y, r.xMin + PatrolInset, r.yMin + PatrolInset, r.xMax - PatrolInset, r.yMax - PatrolInset, speed, out float x, out float y))
            {
                var goal = new Vector2(x, y);
                dir = brain.PassesWalls ? (goal - at).normalized : area.Steer(at, goal, ProbeRadius);
                if (Mathf.Abs(dir.x) > 0.1f) sr.flipX = dir.x > 0;
                Move(dir * Mathf.Min(speed * dt, Vector2.Distance(at, goal)));
            }
            else hurry = false;
            brain.OnPatrol(dir, dt);
        }

        /// <summary>Honí hráče v dosahu a při kontaktu zaútočí.</summary>
        public void Chase(float dt, float speed)
        {
            if (CanFollow && Dist > Definition.ChaseRange) return;
            // u hráče se zastaví a rozejde se, až když se hráč vzdálí; jinak by se smečka při uhýbání chvěla
            // Smečka musí nechat místo po obvodu i dalším krysám.
            float stop = Definition.Behavior == EnemyBehavior.Pack ? Radius + Definition.AttackRange + 0.2f : Radius * 1.1f;
            settled = Dist <= stop + (settled ? 0.25f : 0f) && InReach;
            if (!settled && !IsBiting) Approach(dt, speed);
            ContactAttack();
        }

        /// <summary>Rána hráči plnou silou. Kryt ji může zastavit, trny ji nepříteli vrátí.</summary>
        /// <param name="unstoppable">Rozběh a skok bosse: štít ho nezastaví.</param>
        public bool HurtPlayer(bool unstoppable = false, string attack = "contact") =>
            player.Hurt(Damage, Definition.Id, unstoppable ? (Vector2?)null : transform.position, this, attack: attack);

        private float tickDt, biteLeft;
        private float interruptReadyAt;
        /// <summary>Napřahuje se ke kousnutí nebo ráně zblízka.</summary>
        public bool IsBiting => biteLeft > 0f;
        /// <summary>Napřahuje se k jakékoli ráně: je čas uhnout, krýt se, nebo ho těžkým úderem zarazit.</summary>
        public bool IsWindingUp => IsBiting || (brain != null && brain.IsWindingUp);
        public float WindupProgress => IsBiting ? 1f - biteLeft / Definition.ContactWindup : brain != null ? brain.WindupProgress : 0f;

        /// <summary>
        /// Kontaktní útok: když je hráč na dosah a útok je nabitý, krátce se napřáhne a kousne. Kdo mezitím ustoupil, tomu nic není.
        /// Vrací true, když hráč utržil zásah.
        /// </summary>
        /// <param name="atOnce">Bez nápřahu (výpad hada ze suti).</param>
        public bool ContactAttack(bool atOnce = false)
        {
            if (IsBiting)
            {
                biteLeft -= tickDt;
                if (IsBiting) return false;
                atkCd = Definition.AttackSpeed;
                return InReach && HurtPlayer();
            }
            if (atkCd > 0 || !InReach) return false;
            if (!atOnce && Definition.ContactWindup > 0f) { biteLeft = Definition.ContactWindup; return false; }
            atkCd = Definition.AttackSpeed;
            View.Strike(DirToPlayer);
            return HurtPlayer();
        }

        /// <summary>Těžký úder do nápřahu: rána nepřijde a nepřítel se zapotácí. Vrací true, když bylo co přerušit.</summary>
        public bool Interrupt(float stunSeconds)
        {
            if (Time.time < interruptReadyAt)
            {
                if (IsWindingUp) DamageText.Show(transform.position + Vector3.up * Height, Loc.T("Resists interruption"), DamageText.Bad);
                return false;
            }
            bool stopped = IsBiting;
            if (stopped) { biteLeft = 0f; atkCd = Definition.AttackSpeed; }
            stopped |= brain != null && brain.Interrupt();
            if (!stopped) return false;
            interruptReadyAt = Time.time + (Definition.IsBoss ? Config.skills.bossInterruptRecovery : Config.skills.enemyInterruptRecovery);
            Stun(stunSeconds);
            View.Cancel();
            return true;
        }
    }
}
