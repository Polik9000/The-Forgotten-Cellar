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

        public override bool IsWindingUp => slam != null && slam.Phase == BossAttackPhase.Windup;
        public override bool Committed => IsWindingUp;
        public override bool OwnsColor => IsWindingUp;

        protected override void OnInit() => slam = new BossAttack(Body.Definition.AttackWindup, Body.Definition.AttackSpeed, FirstAttackDelay);

        public override void Tick(float dt)
        {
            var def = Body.Definition;
            bool was = IsWindingUp;
            slam.Tick(dt, Body.Dist <= Body.Radius + def.AttackRange);
            if (IsWindingUp && !was) DangerZone.Circle(Body, (Vector2)transform.position + Body.DirToPlayer * Mathf.Min(Body.Dist, Body.Radius + 0.4f), def.AttackRange, def.AttackWindup, Body.Damage);
            if (IsWindingUp) { Body.Renderer.color = Color.Lerp(Color.white, EnemyController.WindupColor, slam.WindupProgress * 0.7f); return; }
            if (Body.Dist > Body.Radius + 0.3f) Body.Approach(dt, def.Speed);
        }

        public override float FilterDamage(float damage, Vector2 from, bool magic)
        {
            var def = Body.Definition;
            return StoneSkin.Taken(damage, def.ArmorOnFloor(Body.Floor), def.LeastDamage, Body.IsChilled, def.ChilledDamage);
        }
    }
}
