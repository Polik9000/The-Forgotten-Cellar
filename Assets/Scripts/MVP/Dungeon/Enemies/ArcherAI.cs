using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>
    /// Kostlivec lučištník (Archer): drží odstup (Core KiteBehavior), viditelně natáhne luk a vystřelí. Při míření stojí. Šíp letí rovně
    /// tam, kde hráč stál při výstřelu, a zastaví ho každá překážka.
    /// </summary>
    public class ArcherAI : EnemyBrain
    {
        /// <summary>První šíp nejdřív takhle dlouho po začátku boje (s).</summary>
        private const float FirstShotDelay = 0.8f;
        /// <summary>Kde drží šíp při natahování (dlaždice od středu).</summary>
        private const float NockDistance = 0.55f;

        private KiteBehavior kite;
        private BossAttack shot;
        private SpriteRenderer nocked;

        public bool IsAiming => shot != null && shot.Phase == BossAttackPhase.Windup;
        public override bool Committed => IsAiming;
        public override bool HandlesLostSight => true;
        public override float WindupProgress => shot != null ? shot.WindupProgress : 0f;
        /// <summary>Míří zdálky, zblízka se mu bránit nemusí.</summary>
        public override bool IsWindingUp => false;
        public override bool Interrupt()
        {
            if (!shot.Cancel()) return false;
            nocked.enabled = false;
            return true;
        }

        protected override void OnInit()
        {
            var def = Body.Definition;
            kite = def.CreateKite();
            shot = new BossAttack(def.AttackWindup, def.ShotCooldown, FirstShotDelay);
            nocked = World.MakeSprite("NockedArrow", Body.Config.art.arrow, transform.position, 0, transform, false).GetComponent<SpriteRenderer>();
            nocked.enabled = false;
        }

        public override void Tick(float dt)
        {
            var def = Body.Definition;
            float dist = Body.Dist;
            if (Body.CanFollow && dist > def.ChaseRange) return;
            // na schovaného nestřílí, nejdřív si ho obejde
            bool hidden = !Body.CanFollow || LineOfSight.Blocked(transform.position, Body.Player.transform.position);
            if (!IsAiming)
            {
                switch (kite.Decide(dist, hidden, Body.LosesSightBackwards, dt))
                {
                    case KiteMove.Approach: Body.Approach(dt, def.Speed); break;
                    case KiteMove.Retreat: Body.Move(-Body.DirToPlayer * def.Speed * dt); break;
                }
            }
            if (shot.Tick(dt, !hidden && dist <= kite.MaxRange)) Shoot();
            ShowAim();
        }

        private void ShowAim()
        {
            nocked.enabled = IsAiming;
            if (!IsAiming) return;
            var dir = Body.DirToPlayer;
            Body.Renderer.flipX = dir.x > 0;
            // napínání: šíp se s postupem nápřahu stahuje dozadu
            nocked.transform.position = transform.position + (Vector3)(dir * (NockDistance - 0.25f * shot.WindupProgress));
            nocked.transform.rotation = Rotation(dir);
            nocked.sortingOrder = Body.Renderer.sortingOrder + 1;
        }

        private static Quaternion Rotation(Vector2 dir) => Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);

        private void Shoot()
        {
            var def = Body.Definition;
            var dir = Body.DirToPlayer;
            var go = World.MakeSprite("Arrow", Body.Config.art.arrow, transform.position, 1600);
            go.transform.rotation = Rotation(dir);
            var a = go.AddComponent<ArrowProjectile>();
            a.velocity = dir * def.ShotSpeed; a.player = Body.Player; a.bounds = Body.Bounds;
            a.damage = Body.Damage; a.source = def.Id;
        }
    }
}
