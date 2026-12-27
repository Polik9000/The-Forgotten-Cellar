using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>Pavouk (Ranged): drží odstup (Core KiteBehavior) a střílí pavučinu, která zpomalí hráče.</summary>
    public class SpiderAI : EnemyBrain
    {
        private KiteBehavior kite;

        protected override void OnInit()
        {
            kite = Body.Definition.CreateKite();
        }

        public override void Tick(float dt)
        {
            var def = Body.Definition;
            float dist = Body.Dist;
            if (dist > def.ChaseRange) return;
            // schovaného hráče obchází, dokud na něj neuvidí; do překážky nestřílí
            bool hidden = LineOfSight.Blocked(transform.position, Body.Player.transform.position);
            if (!Body.IsBiting) switch (kite.Decide(dist, hidden, Body.LosesSightBackwards, dt))
            {
                case KiteMove.Approach: Body.Approach(dt, def.Speed); break;
                case KiteMove.Retreat: Body.Move(-Body.DirToPlayer * def.Speed * dt); break;
            }
            if (kite.Tick(dt, hidden ? float.MaxValue : Body.Dist))
            {
                var g = World.MakeSprite("Web", Body.Config.art.webProjectile, transform.position, 1600);
                var w = g.AddComponent<WebProjectile>();
                w.velocity = Body.DirToPlayer * def.ShotSpeed; w.player = Body.Player; w.bounds = Body.Bounds;
            }
            Body.ContactAttack();
        }
    }
}
