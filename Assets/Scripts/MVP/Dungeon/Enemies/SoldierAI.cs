using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>
    /// Kostlivec voják (Shielded): štít ho kryje zepředu a má vlastní životy (Core ShieldGuard). Otáčí se pomalu, takže ho jde
    /// oběhnout, a seká s nápřahem jen před sebe: kdo je za ním, tomu nic neudělá.
    /// </summary>
    public class SoldierAI : EnemyBrain
    {
        /// <summary>Jak daleko od těla drží štít (dlaždice) a jak dlouho štít po ráně bliká (s).</summary>
        private const float ShieldDistance = 0.5f, ShieldFlash = 0.12f;
        private static readonly Color BlockColor = new Color(1f, 0.95f, 0.5f);

        private ShieldGuard guard;
        private BossAttack swing;
        private SpriteRenderer shield;
        private float shieldFlash;

        public bool HasShield => guard.HasShield;
        /// <summary>Kam se dívá a kam míří štít (stupně, 0 = doprava).</summary>
        public float Facing => guard.Facing;
        public bool IsSwinging => swing != null && swing.Phase == BossAttackPhase.Windup;
        public override bool IsWindingUp => IsSwinging;
        public override bool Committed => IsSwinging;
        public override bool OwnsColor => IsSwinging;

        private static float Angle(Vector2 v) => Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg;
        private float ToPlayer => Angle(Body.DirToPlayer);
        private bool CanStrike => Body.CanFollow && Body.InReach && guard.IsInFront(ToPlayer);

        protected override void OnInit()
        {
            var def = Body.Definition;
            guard = def.CreateShield(Body.Floor, Body.Player != null ? ToPlayer : 180f);
            swing = new BossAttack(def.AttackWindup, def.AttackSpeed);
            shield = World.MakeSprite("Shield", Body.Config.art.skeletonShield, transform.position, 0, transform, false).GetComponent<SpriteRenderer>();
            shield.gameObject.SetActive(guard.HasShield);
            PlaceShield();
        }

        public override void Tick(float dt)
        {
            var def = Body.Definition;
            if (Body.CanFollow && Body.Dist > def.ChaseRange) return;
            if (!IsSwinging)
            {
                if (Body.CanFollow) guard.TurnTo(ToPlayer, dt);
                if (!Body.InReach || !Body.CanFollow) Body.Approach(dt, def.Speed);
            }
            if (swing.Tick(dt, CanStrike) && CanStrike) Body.HurtPlayer();
            if (IsSwinging) Body.Renderer.color = Color.Lerp(Color.white, EnemyController.WindupColor, swing.WindupProgress);
            shieldFlash -= dt;
            PlaceShield();
        }

        public override void OnPatrol(Vector2 dir, float dt)
        {
            if (dir != Vector2.zero) guard.TurnTo(Angle(dir), dt);
            PlaceShield();
        }

        /// <summary>Štít stojí před ním ve směru, kam se dívá; když se dívá nahoru, je za tělem.</summary>
        private void PlaceShield()
        {
            float rad = guard.Facing * Mathf.Deg2Rad;
            var dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
            Body.Renderer.flipX = dir.x > 0;
            shield.transform.position = transform.position + (Vector3)(dir * ShieldDistance);
            shield.transform.rotation = Quaternion.Euler(0, 0, guard.Facing);
            shield.sortingOrder = Body.Renderer.sortingOrder + (dir.y > 0.3f ? -1 : 1);
            shield.color = shieldFlash > 0 ? BlockColor : Color.white;
        }

        public override float FilterDamage(float damage, Vector2 from, bool magic)
        {
            float through = guard.Absorb(damage, Angle(from - (Vector2)transform.position));
            if (through > 0) return through;
            shieldFlash = ShieldFlash;
            if (guard.HasShield) return 0f;
            var broken = World.MakeSprite("BrokenShield", shield.sprite, shield.transform.position, 1600);
            broken.transform.rotation = shield.transform.rotation;
            broken.AddComponent<TimedVisual>().life = 0.4f;
            shield.gameObject.SetActive(false);
            return 0f;
        }
    }
}
