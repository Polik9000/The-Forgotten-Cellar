using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>Kapsář ukradne věc po zásahu a snaží se uniknout. Zabitím hráč získá věc zpět.</summary>
    public sealed class PickpocketAI : EnemyBrain
    {
        private bool Carrying => Body.SpawnIndex > 0 && GameSession.StolenBy == Body.SpawnIndex && GameSession.StolenItem != null;
        public override bool Committed => Carrying;
        public override bool StaysActive => Carrying;

        public override void Tick(float dt)
        {
            if (Carrying)
            {
                var away = -Body.DirToPlayer;
                if (Body.Dist > 6f) return;
                if (!Body.CanStandAt((Vector2)transform.position + away * 0.6f))
                {
                    var side = new Vector2(-away.y, away.x);
                    away = Body.CanStandAt((Vector2)transform.position + side * 0.6f) ? side : -side;
                }
                Body.Renderer.flipX = away.x > 0f;
                Body.Move(away * Body.Definition.Speed * dt);
                return;
            }
            if (!Body.InReach && !Body.IsBiting) Body.Approach(dt, Body.Definition.Speed);
            if (Body.SpawnIndex <= 0 || !Body.ContactAttack()) return;
            var item = GameSession.Steal(Body.Rng, Body.SpawnIndex);
            if (item != null) GameSession.Say(Loc.F("The pickpocket grabbed your {0}. Catch them!", GameSession.Name(item)));
        }

        public override void OnDeath()
        {
            if (Carrying) GameSession.ReturnStolen();
        }
    }
}
