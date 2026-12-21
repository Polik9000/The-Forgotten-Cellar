using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>Netopýr (Erratic): cik-cak lety s pauzami (Core BatFlight).</summary>
    public class BatAI : EnemyBrain
    {
        private BatFlight bat;
        private float bob;

        protected override void OnInit()
        {
            bat = new BatFlight(Body.Definition.BatFlight, Body.Rng);
        }

        public override void Tick(float dt)
        {
            bob += dt * 6f;
            var def = Body.Definition;
            bat.Tick(dt);
            if (bat.Phase == BatPhase.Flying && Body.Dist <= def.ChaseRange)
            {
                // cik-cak: hlavní směr k hráči stočený o ±40°
                var dir = Quaternion.Euler(0, 0, 40f * bat.ZigZagSign) * (Vector3)Body.DirToPlayer;
                Body.Move((Vector2)dir * def.Speed * dt);
                transform.position += Vector3.up * (Mathf.Sin(bob) * 0.01f);
            }
            Body.ContactAttack();
        }
    }
}
