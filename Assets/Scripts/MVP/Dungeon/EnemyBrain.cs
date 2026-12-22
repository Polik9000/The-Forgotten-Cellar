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

        /// <summary>Přidá mozek podle chování. Boss má BossAI.</summary>
        public static EnemyBrain AddFor(GameObject go, EnemyBehavior b)
        {
            switch (b)
            {
                case EnemyBehavior.Pack: return go.AddComponent<RatAI>();
                case EnemyBehavior.Erratic: return go.AddComponent<BatAI>();
                case EnemyBehavior.Ambusher: return go.AddComponent<SnakeAI>();
                case EnemyBehavior.Charger: return go.AddComponent<DogAI>();
                case EnemyBehavior.Ranged: return go.AddComponent<SpiderAI>();
                case EnemyBehavior.Puller: return go.AddComponent<ToadAI>();
                case EnemyBehavior.Boss: return go.AddComponent<BossAI>();
                default: return null;
            }
        }

        /// <summary>Typ mozku pro dané chování (testy, editor).</summary>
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
                default: return null;
            }
        }
    }
}
