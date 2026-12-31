using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>
    /// Kultista (Curser): drží odstup a zaříkává kletbu, po které hráče chvíli nic nevyléčí. Zásah ho přeruší a za překážku na hráče
    /// nedosáhne (Core InterruptibleCast).
    /// </summary>
    public class CultistAI : EnemyBrain
    {
        private const float FirstCastDelay = 0.6f, SignHeight = 1.9f;
        private static readonly Color CastColor = new Color(0.8f, 0.45f, 1f);

        private InterruptibleCast cast;
        private KiteBehavior kite;
        private SpriteRenderer sign, tether;

        public bool IsCasting => cast != null && cast.IsCasting;
        public override bool Committed => IsCasting;
        public override bool OwnsColor => IsCasting;

        protected override void OnInit()
        {
            var def = Body.Definition;
            cast = new InterruptibleCast(def.AttackWindup, def.ShotCooldown, FirstCastDelay);
            kite = new KiteBehavior(def.KeepDistanceMin, def.KeepDistanceMax, def.ShotCooldown);
            sign = World.MakeSprite("CurseSign", Body.Config.art.curse, transform.position + Vector3.up * SignHeight, 1600, transform, false).GetComponent<SpriteRenderer>();
            World.Glow(sign);
            sign.enabled = false;
            tether = World.MakeSprite("CurseTether", Body.Config.art.pixel, transform.position, 1599, transform, false).GetComponent<SpriteRenderer>();
            World.Glow(tether);
            tether.enabled = false;
        }

        public override void Tick(float dt)
        {
            var def = Body.Definition;
            bool sees = Body.Dist <= def.ChaseRange && !LineOfSight.Blocked(transform.position, Body.Player.transform.position);
            if (cast.Tick(dt, sees && !GameSession.IsCursed))
            {
                Body.HurtPlayer();
                GameSession.Curse(def.CurseTime);
                GameSession.Say(Loc.T("Cursed! Nothing can heal you for a while."));
            }
            sign.enabled = tether.enabled = IsCasting;
            if (IsCasting)
            {
                // znak nad hlavou roste: kdo ho vidí, ví, kolik má času
                sign.transform.localScale = Vector3.one * (0.4f + 0.8f * cast.Progress);
                Body.Renderer.color = Color.Lerp(Color.white, CastColor, 0.4f + 0.6f * cast.Progress);
                Vector2 from = (Vector2)transform.position + Vector2.up * Body.Height;
                Vector2 target = (Vector2)Body.Player.transform.position + Vector2.up * 0.65f;
                Vector2 line = target - from;
                tether.transform.SetPositionAndRotation((from + target) * 0.5f, Quaternion.Euler(0, 0, Mathf.Atan2(line.y, line.x) * Mathf.Rad2Deg));
                var size = tether.sprite.bounds.size;
                tether.transform.localScale = new Vector3(line.magnitude / size.x, (0.035f + 0.055f * cast.Progress) / size.y, 1f);
                tether.color = new Color(CastColor.r, CastColor.g, CastColor.b, 0.4f + 0.5f * cast.Progress);
                return;
            }
            switch (kite.Decide(Body.Dist, !sees, Body.LosesSightBackwards, dt))
            {
                case KiteMove.Approach: Body.Approach(dt, def.Speed); break;
                case KiteMove.Retreat: Body.Move(-Body.DirToPlayer * def.Speed * dt); break;
            }
        }

        public override float FilterDamage(float damage, Vector2 from, bool magic)
        {
            if (cast.Interrupt()) { sign.enabled = tether.enabled = false; GameSession.Say(Loc.T("You broke the curse!")); }
            return damage;
        }
    }
}
