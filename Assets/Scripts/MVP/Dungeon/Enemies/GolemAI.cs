using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>
    /// Kamenný golem (Crusher): pomalý a velmi odolný. Napřáhne se a udeří do země na označené místo. Kůže ubere kus z každé rány,
    /// takže se vyplatí těžký úder, a zmrzlý kámen praská (Core StoneSkin).
    /// </summary>
    public class GolemAI : EnemyBrain
    {
        private const float FirstAttackDelay = 0.5f;
        private BossAttack slam;
        private DangerZone zone;

        public override bool IsWindingUp => slam != null && slam.Phase == BossAttackPhase.Windup;
        public override bool Committed => IsWindingUp;
        public override float WindupProgress => slam != null ? slam.WindupProgress : 0f;
        public override bool Interrupt()
        {
            if (!slam.Cancel()) return false;
            if (zone != null) Destroy(zone.gameObject);
            return true;
        }

        protected override void OnInit() => slam = new BossAttack(Body.Definition.AttackWindup, Body.Definition.AttackSpeed, FirstAttackDelay);

        public override void Tick(float dt)
        {
            var def = Body.Definition;
            bool was = IsWindingUp;
            slam.Tick(dt, Body.Dist <= Body.Radius + def.AttackRange && Body.HasClearLine);
            if (IsWindingUp && !was) zone = DangerZone.Circle(Body, (Vector2)transform.position + Body.DirToPlayer * Mathf.Min(Body.Dist, Body.Radius + 0.4f), def.AttackRange, def.AttackWindup, Body.Damage);
            if (IsWindingUp) return;
            if (Body.Dist > Body.Radius + 0.3f || !Body.HasClearLine) Body.Approach(dt, def.Speed);
        }

        public override float FilterDamage(float damage, Vector2 from, bool magic)
        {
            var def = Body.Definition;
            return StoneSkin.Taken(damage, def.ArmorOnFloor(Body.Floor), def.LeastDamage, Body.IsChilled, def.ChilledDamage);
        }
    }
}
