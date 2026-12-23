using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>Obří ropucha (Puller): jazykem přitáhne hráče, jen když mezi nimi není zeď (Core TongueAttack).</summary>
    public class ToadAI : EnemyBrain
    {
        private TongueAttack tongue;

        public override bool Committed => tongue != null && tongue.Phase == TonguePhase.Windup;

        protected override void OnInit()
        {
            tongue = Body.Definition.CreateTongue();
        }

        public override void Tick(float dt)
        {
            var def = Body.Definition;
            float dist = Body.Dist;
            if (dist > def.ChaseRange) return;
            // zeď se hledá jen v dosahu jazyka: mimo dosah je podmínka neplatná i bez ní
            bool wallBetween = dist <= tongue.Range && LineOfSight.Blocked(transform.position, Body.Player.transform.position);
            // hráče, který už stojí u ní, jazykem netahá (odstrčilo by ho to od ní pryč)
            if (tongue.Update(dt, dist, wallBetween || dist < def.TongueMinRange))
            {
                var dir = Body.DirToPlayer;
                var g = World.MakeSprite("Tongue", Body.Config.art.tongue, transform.position + (Vector3)(dir * 1.0f), 1600, null, false);
                g.transform.localScale = new Vector3(dist / 0.15f, World.SpriteScale, 1);
                g.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
                g.transform.position = transform.position + (Vector3)(dir * dist * 0.5f);
                g.AddComponent<TimedVisual>().life = 0.25f;
                Body.Player.Pull((Vector2)transform.position + dir * 0.9f);
                Body.Player.Stun(Body.Config.status.TongueStunDuration);
                GameSession.Say(Loc.T("The toad's tongue stuns you and pulls you in!"));
            }
            else if (tongue.Phase != TonguePhase.Windup)
            {
                if (dist > Body.Radius * 1.1f) Body.Approach(dt, def.Speed);
            }
            else Body.Renderer.color = new Color(1f, 0.85f, 0.4f);
            Body.ContactAttack();
        }
    }
}
