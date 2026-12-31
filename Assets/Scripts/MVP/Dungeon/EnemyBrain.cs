using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>
    /// Chování nepřítele jako samostatná komponenta. EnemyController drží HP, smrt a pohyb,
    /// mozek rozhoduje, co nepřítel dělá v každém snímku. Čísla jsou v EnemyDefinition assetu.
    /// </summary>
    public abstract class EnemyBrain : MonoBehaviour
    {
        public EnemyController Body { get; private set; }

        /// <summary>Volá EnemyController po nastavení definice, hráče a hranic místnosti (dřív než první Tick).</summary>
        public void Init(EnemyController body)
        {
            Body = body;
            OnInit();
        }

        protected virtual void OnInit() { }

        public abstract void Tick(float dt);

        /// <summary>Schovaný had se trefit nedá.</summary>
        public virtual bool CanBeHit => true;

        /// <summary>True, když mozek sám řídí barvu spritu (schovaný had) a EnemyController ji nemá přepisovat.</summary>
        public virtual bool OwnsColor => false;

        /// <summary>True, když nepřítel právě dělá něco, do čeho mu ostatní nemají strkat (rozběh, nápřah, výpad, úkryt).</summary>
        public virtual bool Committed => false;

        /// <summary>Napřahuje se k ráně zblízka: je čas ustoupit nebo se krýt.</summary>
        public virtual bool IsWindingUp => WindupProgress > 0f;

        /// <summary>Jak daleko je nápřah (0 = žádný, 1 = teď udeří). Podle něj se pohybuje tělo.</summary>
        public virtual float WindupProgress => 0f;

        /// <summary>Těžký úder do nápřahu: přestane s ním. Vrací false, když nebylo co přerušit nebo to nejde.</summary>
        public virtual bool Interrupt() => false;

        /// <summary>Uprostřed něčeho, z čeho ho nic nevytrhne (skok, rozběh bosse): omráčení neplatí.</summary>
        public virtual bool Unshakable => false;

        /// <summary>Kdo o hráči neví, chodí po místnosti. Ne nástraha (schovaný had, mimik) ani boss.</summary>
        public virtual bool Patrols => true;

        /// <summary>Krok hlídky daným směrem (voják se za chůzí otáčí i se štítem).</summary>
        public virtual void OnPatrol(Vector2 dir, float dt) { }

        /// <summary>Duch prochází překážkami i zdmi.</summary>
        public virtual bool PassesWalls => false;

        /// <summary>True, když nepřítel hráče pronásleduje dál, i když hráč odejde z jeho místnosti (duch).</summary>
        public virtual bool StaysActive => false;
        public virtual bool HandlesLostSight => false;

        /// <summary>Kolik ze zásahu projde na tělo (štít, nehmotnost). <paramref name="from"/> je místo, odkud rána přišla.</summary>
        public virtual float FilterDamage(float damage, Vector2 from, bool magic) => damage;

        /// <summary>Došly mu životy. True = přesto neumírá (Kostěný rytíř se jen rozpadl).</summary>
        public virtual bool SurvivesZeroHp() => false;

        /// <summary>Začíná lovit hráče (útěk): kdo jen číhá v úkrytu, musí ven, jinak by nikam nešel.</summary>
        public virtual void OnHunt() { }

        /// <summary>Volá se při smrti, než objekt zmizí (sliz se rozdělí, z mimika něco vypadne).</summary>
        public virtual void OnDeath() { }

        /// <summary>Přidá mozek podle chování.</summary>
        public static EnemyBrain AddFor(GameObject go, EnemyBehavior b)
        {
            var type = TypeFor(b);
            return type != null ? (EnemyBrain)go.AddComponent(type) : null;
        }

        /// <summary>Typ mozku pro dané chování.</summary>
        public static System.Type TypeFor(EnemyBehavior b)
        {
            switch (b)
            {
                case EnemyBehavior.Pack: return typeof(RatAI);
                case EnemyBehavior.Erratic: return typeof(BatAI);
                case EnemyBehavior.Ambusher: return typeof(SnakeAI);
                case EnemyBehavior.Charger: return typeof(DogAI);
                case EnemyBehavior.Ranged: return typeof(SpiderAI);
                case EnemyBehavior.Puller: return typeof(ToadAI);
                case EnemyBehavior.Boss: return typeof(BossAI);
                case EnemyBehavior.Shielded: return typeof(SoldierAI);
                case EnemyBehavior.Archer: return typeof(ArcherAI);
                case EnemyBehavior.Splitter: return typeof(SlimeAI);
                case EnemyBehavior.Phaser: return typeof(GhostAI);
                case EnemyBehavior.Reviver: return typeof(GravediggerAI);
                case EnemyBehavior.Mimic: return typeof(MimicAI);
                case EnemyBehavior.BoneKnight: return typeof(BoneKnightAI);
                case EnemyBehavior.Lurker: return typeof(ShadowAI);
                case EnemyBehavior.Curser: return typeof(CultistAI);
                case EnemyBehavior.Blinker: return typeof(ImpAI);
                case EnemyBehavior.Crusher: return typeof(GolemAI);
                case EnemyBehavior.Burrower: return typeof(WormAI);
                case EnemyBehavior.Archmage: return typeof(ArchmageAI);
                case EnemyBehavior.Commander: return typeof(CommanderAI);
                case EnemyBehavior.Huntmaster: return typeof(HuntmasterAI);
                case EnemyBehavior.Guildmaster: return typeof(GuildmasterAI);
                case EnemyBehavior.DarkLord: return typeof(DarkLordAI);
                case EnemyBehavior.Pickpocket: return typeof(PickpocketAI);
                default: return null;
            }
        }
    }
}
