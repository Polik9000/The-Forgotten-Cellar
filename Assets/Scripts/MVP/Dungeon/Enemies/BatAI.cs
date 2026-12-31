using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>Netopýr (Erratic): cik-cak lety s pauzami (Core BatFlight).</summary>
    public class BatAI : EnemyBrain
    {
        private BatFlight bat;
        private float bob;
        private float retreatLeft;

        protected override void OnInit()
        {
            bat = new BatFlight(Body.Definition.BatFlight, Body.Rng);
        }

        public override void Tick(float dt)
        {
            bob += dt * 6f;
            var def = Body.Definition;
            bat.Tick(dt);
            if (retreatLeft > 0f)
            {
                retreatLeft -= dt;
                Body.Move(-Body.DirToPlayer * def.Speed * dt);
                return;
            }
            if (!Body.IsBiting && bat.Phase == BatPhase.Flying && (Body.Dist <= def.ChaseRange || !Body.CanFollow))
            {
                // cik-cak: hlavní směr k hráči stočený o ±40°, k tomu lehké houpání
                Vector2 dir = Quaternion.Euler(0, 0, 40f * bat.ZigZagSign) * (Vector3)Body.PathDir;
                Body.Move((dir * def.Speed + Vector2.up * (Mathf.Sin(bob) * 0.6f)) * dt);
            }
            if (Body.ContactAttack())
            {
                Body.RecoverHp(Body.Damage);
                retreatLeft = def.AttackSpeed * 0.5f;
            }
        }
    }
}
